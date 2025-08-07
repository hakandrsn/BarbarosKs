using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.ValueObjects;
using StackExchange.Redis;
using System.Text.Json;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Redis;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// Ammo/Gülle sistemi yöneticisi - Redis tabanlı
    /// Space attack için gülle kullanımı ve yönetimi
    /// Milyonlarca işlem için optimize edilmiş
    /// </summary>
    public class AmmoManager(
        ILogger<AmmoManager> logger,
        IServiceScopeFactory scopeFactory,
        RedisManager redisManager) // IConnectionMultiplexer yerine RedisManager enjekte edildi
    {
        private readonly ILogger<AmmoManager> _logger = logger;
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
        private readonly RedisManager _redisManager = redisManager;

        // --- Ammo Configuration ---
        private const int AMMO_PER_ATTACK = 1;
        private const double RELOAD_TIME_SECONDS = 3.0;

        public async Task InitializeShipAmmoAsync(Guid shipId)
        {
            using var scope = _scopeFactory.CreateScope();
            var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();

            var inventory = (await cannonballService.GetShipCannonballInventoryAsync(shipId)).ToArray();
            if (inventory.Length == 0)
            {
                _logger.LogWarning("No cannonball inventory found for ship {ShipId} during initialization.", shipId);
                return;
            }

            var cannonballsKey = RedisKeyManager.GetPlayerCannonballInventoryKey(shipId);
            var activeCannonballKey = RedisKeyManager.GetPlayerActiveCannonballKey(shipId);

            // 1. Clear any old ammo data for this ship.
            await _redisManager.DeleteAsync([cannonballsKey, activeCannonballKey]);

            // 2. Populate the Hash with the ship's cannonballs.
            var hashEntries = inventory.Select(cb => new HashEntry(cb.CannonballCode, cb.Quantity)).ToArray();
            await _redisManager.HashSetAsync(cannonballsKey, hashEntries);

            // 3. Set the first available cannonball as the active one.
            var firstCannonballCode = inventory.First().CannonballCode;
            await _redisManager.SetStringAsync(activeCannonballKey, firstCannonballCode.ToString());

            // 4. Set expiration for the keys to prevent orphaned data.
            var expiry = TimeSpan.FromHours(24);
            await _redisManager.SetTTLAsync(cannonballsKey, expiry);
            await _redisManager.SetTTLAsync(activeCannonballKey, expiry);

            _logger.LogInformation(
                "Initialized ammo for ship {ShipId}. Active: {ActiveType}. Inventory: {Count} types.",
                shipId, firstCannonballCode, inventory.Length);
        }

        public async Task<AmmoCheckResult> CheckAndConsumeAmmoAsync(Guid shipId)
        {
            var activeCannonballKey = RedisKeyManager.GetPlayerActiveCannonballKey(shipId);
            var activeCannonballCodeStr = await _redisManager.GetStringAsync(activeCannonballKey);
            if (string.IsNullOrEmpty(activeCannonballCodeStr) ||
                !int.TryParse(activeCannonballCodeStr, out int activeCannonballCode))
            {
                await InitializeShipAmmoAsync(shipId);
                return AmmoCheckResult.Failed("Ammo state was missing, re-initializing. Please try again.");
            }

            var cannonballsKey = RedisKeyManager.GetPlayerCannonballInventoryKey(shipId);
            var remaining =
                await _redisManager.HashIncrementAsync(cannonballsKey, activeCannonballCode.ToString(),
                    -AMMO_PER_ATTACK);

            if (remaining < 0)
            {
                // Mühimmat yetersizse, işlemi geri al.
                await _redisManager.HashIncrementAsync(cannonballsKey, activeCannonballCode.ToString(),
                    AMMO_PER_ATTACK);
                var newActiveCode = await SwitchToNextAvailableCannonballAsync(shipId, cannonballsKey);
                if (newActiveCode.HasValue)
                {
                    await _redisManager.HashIncrementAsync(cannonballsKey, newActiveCode.Value.ToString(),
                        -AMMO_PER_ATTACK);
                    activeCannonballCode = newActiveCode.Value;
                }
                else
                {
                    return AmmoCheckResult.Failed("No usable ammunition available.");
                }
            }

            var newQuantity = await _redisManager.HashGetLongAsync(cannonballsKey, activeCannonballCode.ToString());
            _ = Task.Run(async () =>
                await SyncAmmoToDatabase(shipId, activeCannonballCode, (int)newQuantity.GetValueOrDefault()));

            var cannonballBonuses = await GetCannonballBonusesFromRedisAsync(activeCannonballCode);

            return AmmoCheckResult.Success(new AmmoConsumeData
            {
                CannonballTypeUsed = activeCannonballCode,
                CannonballBonuses = cannonballBonuses
            });
        }

        private async Task<int?> SwitchToNextAvailableCannonballAsync(Guid shipId, string cannonballsKey)
        {
            var allAmmo = await _redisManager.HashGetAllAsync(cannonballsKey);
            var availableType = allAmmo.FirstOrDefault(entry => entry.Value.TryParse(out int qty) && qty > 0);

            if (availableType.Name.IsNull)
            {
                _logger.LogWarning("Ship {ShipId} has no ammunition left to switch to.", shipId);
                return null;
            }

            var newActiveCode = int.Parse(availableType.Name);
            var activeCannonballKey = RedisKeyManager.GetPlayerActiveCannonballKey(shipId);
            await _redisManager.SetStringAsync(activeCannonballKey, newActiveCode.ToString());

            _logger.LogInformation("Ship {ShipId} automatically switched to cannonball type {NewType}.", shipId,
                newActiveCode);
            return newActiveCode;
        }
        
        /// <summary>
        /// Changes the ship's active cannonball type. (YENİ METOD)
        /// </summary>
        public async Task<bool> ChangeCannonballTypeAsync(Guid shipId, int newCannonballCode)
        {
            try
            {
                var cannonballsKey = RedisKeyManager.GetPlayerCannonballInventoryKey(shipId);
                
                // Check if the player owns this type of cannonball and has more than 0.
                var quantity = await _redisManager.HashGetLongAsync(cannonballsKey, newCannonballCode.ToString());
                if (!quantity.HasValue || quantity.Value <= 0)
                {
                    _logger.LogWarning("Attempt to switch to unavailable cannonball type {Type} for ship {ShipId}.", newCannonballCode, shipId);
                    return false;
                }

                var activeCannonballKey = RedisKeyManager.GetPlayerActiveCannonballKey(shipId);
                await _redisManager.SetStringAsync(activeCannonballKey, newCannonballCode.ToString());
                
                _logger.LogInformation("Player {ShipId} changed active cannonball to {NewType}", shipId, newCannonballCode);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing cannonball type for ship {ShipId}", shipId);
                return false;
            }
        }

        private async Task<CannonballBonuses> GetCannonballBonusesFromRedisAsync(int cannonballCode)
        {
            var statsKey = RedisKeyManager.GetCannonballStatsKey(cannonballCode);
            var bonuses = await _redisManager.GetAsync<CannonballBonuses>(statsKey);

            if (bonuses != null) return bonuses;

            using var scope = _scopeFactory.CreateScope();
            var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
            var bonusesFromDb = await cannonballService.GetCannonballBonusesAsync(cannonballCode);

            await _redisManager.SetAsync(statsKey, bonusesFromDb, TimeSpan.FromHours(24));
            return bonusesFromDb;
        }

        /// <summary>
        /// Caches all static cannonball data from the database into Redis on startup. (YENİDEN EKLENDİ)
        /// </summary>
        public async Task CacheAllCannonballTypesAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var cannonballTypes = await cannonballService.GetAllCannonballTypesAsync();

                var cannonballTypeDtos = cannonballTypes as CannonballTypeDto[] ?? cannonballTypes.ToArray();
                foreach (var cannonballType in cannonballTypeDtos)
                {
                    var statsKey = RedisKeyManager.GetCannonballStatsKey(cannonballType.Code);
                    var bonuses = await cannonballService.GetCannonballBonusesAsync(cannonballType.Code);
                    // Static data shouldn't expire unless updated, so we don't set an expiry.
                    await _redisManager.SetAsync(statsKey, bonuses, expiry: null);
                }

                _logger.LogInformation("Cached stats for {Count} cannonball types to Redis.",
                    cannonballTypeDtos.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching cannonball types to Redis on startup.");
                // Re-throw the exception to allow the startup logic in Program.cs to catch it
                // and decide whether to terminate the application.
                throw;
            }
        }

        private async Task SyncAmmoToDatabase(Guid shipId, int cannonballCode, int newQuantity)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                await cannonballService.UpdateShipCannonballQuantityAsync(shipId, cannonballCode, newQuantity);
                _logger.LogDebug("Synced ammo to DB for ship {ShipId}, cannonball {Code}: {Quantity}", shipId,
                    cannonballCode, newQuantity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to sync ammo to DB for ship {ShipId}, cannonball {Code}", shipId,
                    cannonballCode);
            }
        }
    }

    #region Supporting Classes

    public class AmmoCheckResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public AmmoConsumeData? ConsumeData { get; set; }

        public static AmmoCheckResult Success(AmmoConsumeData data) =>
            new() { IsSuccess = true, Message = "Success", ConsumeData = data };

        public static AmmoCheckResult Failed(string message) =>
            new() { IsSuccess = false, Message = message };
    }

    public class AmmoConsumeData
    {
        public int CannonballTypeUsed { get; set; }
        public int RemainingAmmo { get; set; }
        public int TotalAmmo { get; set; }
        public CannonballBonuses CannonballBonuses { get; set; } = null!;
        public double ReloadTimeSeconds { get; set; }
    }
    #endregion
}