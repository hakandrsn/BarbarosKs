using System.Collections.Concurrent;
using System.Diagnostics;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.World;
using StackExchange.Redis;
using System.Text.Json;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// Ammo/Gülle sistemi yöneticisi - Redis tabanlı
    /// Space attack için gülle kullanımı ve yönetimi
    /// Milyonlarca işlem için optimize edilmiş
    /// </summary>
    public class AmmoManager
    {
        private readonly ILogger<AmmoManager> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly GameWorld _gameWorld;
        private readonly IDatabase _redisDb;

        // Redis Keys
        private const string AMMO_PREFIX = "ammo:";
        private const string CANNONBALL_STATS_PREFIX = "cannonball:stats:";
        private const string CANNONBALL_TYPES_PREFIX = "cannonball:types:";

        // Ammo configuration
        private const int DEFAULT_AMMO_CAPACITY = 100;
        private const int AMMO_PER_ATTACK = 1;
        private const double RELOAD_TIME_SECONDS = 3.0;
        private const int REDIS_EXPIRY_HOURS = 24;

        public AmmoManager(
            ILogger<AmmoManager> logger,
            IServiceScopeFactory scopeFactory,
            GameWorld gameWorld,
            IConnectionMultiplexer redis)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _gameWorld = gameWorld ?? throw new ArgumentNullException(nameof(gameWorld));
            _redisDb = redis.GetDatabase();
        }

        /// <summary>
        /// Ship'in ammo state'ini database'den alıp Redis'e yükler
        /// </summary>
        public async Task InitializeShipAmmoAsync(Guid shipId)
        {
            try
            {
                _logger.LogDebug("Initializing ammo for ship {ShipId}", shipId);
                
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();

                // Ship'in inventory'sinden gülle verilerini al
                var cannonballInventory = await cannonballService.GetShipCannonballInventoryAsync(shipId);
                var shipCannonballInventoryDtos = cannonballInventory.ToArray();

                _logger.LogDebug("Found {Count} cannonball types for ship {ShipId}: {Types}", 
                    shipCannonballInventoryDtos.Length, shipId, 
                    string.Join(", ", shipCannonballInventoryDtos.Select(cb => $"{cb.CannonballCode}:{cb.Quantity}")));

                if (!shipCannonballInventoryDtos.Any())
                {
                    _logger.LogWarning("No cannonball inventory found for ship {ShipId}", shipId);
                    return;
                }

                // Redis'e ammo state'ini kaydet
                var ammoState = new ShipAmmoState
                {
                    ShipId = shipId,
                    TotalAmmo = shipCannonballInventoryDtos.Sum(cb => cb.Quantity),
                    CurrentAmmo = shipCannonballInventoryDtos.Sum(cb => cb.Quantity),
                    CannonballTypes =
                        shipCannonballInventoryDtos.ToDictionary(cb => cb.CannonballCode, cb => cb.Quantity),
                    SelectedCannonballType = shipCannonballInventoryDtos.FirstOrDefault()?.CannonballCode ?? 0,
                    LastReloadTime = DateTime.UtcNow,
                    IsReloading = false,
                    MaxCapacity = DEFAULT_AMMO_CAPACITY
                };

                var ammoKey = $"{AMMO_PREFIX}{shipId}";
                var ammoJson = JsonSerializer.Serialize(ammoState);
                await _redisDb.StringSetAsync(ammoKey, ammoJson, TimeSpan.FromHours(REDIS_EXPIRY_HOURS));

                _logger.LogInformation("Initialized ammo for ship {ShipId}: {CurrentAmmo}/{TotalAmmo}, SelectedType: {SelectedType}, Types: {Types}",
                    shipId, ammoState.CurrentAmmo, ammoState.TotalAmmo, ammoState.SelectedCannonballType,
                    string.Join(", ", ammoState.CannonballTypes.Select(kvp => $"{kvp.Key}:{kvp.Value}")));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing ammo for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Redis'ten ship ammo state'ini getirir
        /// </summary>
        private async Task<ShipAmmoState?> GetShipAmmoStateAsync(Guid shipId)
        {
            try
            {
                var ammoKey = $"{AMMO_PREFIX}{shipId}";
                var ammoJson = await _redisDb.StringGetAsync(ammoKey);
                
                if (!ammoJson.HasValue)
                {
                    _logger.LogDebug("No ammo state found in Redis for ship {ShipId}", shipId);
                    return null;
                }

                _logger.LogInformation("ammojson {ammoJson}", ammoJson);
                var ammoState = JsonSerializer.Deserialize<ShipAmmoState>(ammoJson);
                
                if (ammoState != null)
                {
                    _logger.LogDebug("Retrieved ammo state for ship {ShipId}: CurrentAmmo={CurrentAmmo}, IsReloading={IsReloading}, LastReloadTime={LastReloadTime}", 
                        shipId, ammoState.CurrentAmmo, ammoState.IsReloading, ammoState.LastReloadTime);
                }
                
                return ammoState;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ammo state for ship {ShipId}", shipId);
                return null;
            }
        }

        /// <summary>
        /// Ship ammo state'ini Redis'e kaydeder
        /// </summary>
        private async Task SaveShipAmmoStateAsync(ShipAmmoState ammoState)
        {
            try
            {
                var ammoKey = $"{AMMO_PREFIX}{ammoState.ShipId}";
                var ammoJson = JsonSerializer.Serialize(ammoState);
                await _redisDb.StringSetAsync(ammoKey, ammoJson, TimeSpan.FromHours(REDIS_EXPIRY_HOURS));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving ammo state for ship {ShipId}", ammoState.ShipId);
            }
        }

        /// <summary>
        /// Space attack için ammo kullanımını kontrol eder
        /// </summary>
        public async Task<AmmoCheckResult> CheckAndConsumeAmmoAsync(Guid shipId, string attackType = "space")
        {
            try
            {
                _logger.LogDebug("consume ammo {ShipId}", shipId);
                var ammoState = await GetShipAmmoStateAsync(shipId);
                _logger.LogDebug("consume ammo {ammoState}", ammoState);
                if (ammoState == null)
                {
                    _logger.LogDebug("No ammo state found, initializing for ship {ShipId}", shipId);
                    // Redis'ten eski state'i temizle
                    var ammoKey = $"{AMMO_PREFIX}{shipId}";
                    await _redisDb.KeyDeleteAsync(ammoKey);
                    
                    await InitializeShipAmmoAsync(shipId);
                    ammoState = await GetShipAmmoStateAsync(shipId);
                    if (ammoState == null)
                    {
                        _logger.LogError("Failed to initialize ammo state for ship {ShipId}", shipId);
                        return AmmoCheckResult.Failed("Ammo state not found");
                    }
                }

                // Reload kontrolü - reload süresi geçmişse IsReloading'i false yap
                if (ammoState.IsReloading)
                {
                    var reloadTimeRemaining = RELOAD_TIME_SECONDS - (DateTime.UtcNow - ammoState.LastReloadTime).TotalSeconds;
                    if (reloadTimeRemaining > 0)
                    {
                        _logger.LogDebug("Ship {ShipId} is still reloading. {TimeRemaining:F1}s remaining", 
                            shipId, reloadTimeRemaining);
                        return AmmoCheckResult.Failed($"Reloading... {reloadTimeRemaining:F1}s remaining");
                    }
                    else
                    {
                        // Reload süresi geçmiş, IsReloading'i false yap
                        ammoState.IsReloading = false;
                        _logger.LogDebug("Ship {ShipId} reload completed", shipId);
                    }
                }

                // Ammo kontrolü
                if (ammoState.CurrentAmmo < AMMO_PER_ATTACK)
                {
                    _logger.LogWarning("Ship {ShipId} has no ammunition. Current: {CurrentAmmo}, Required: {RequiredAmmo}", 
                        shipId, ammoState.CurrentAmmo, AMMO_PER_ATTACK);
                    return AmmoCheckResult.Failed("No ammunition");
                }

                // Selected cannonball type kontrolü
                if (!ammoState.CannonballTypes.TryGetValue(ammoState.SelectedCannonballType, out var availableAmmo) || 
                    availableAmmo < AMMO_PER_ATTACK)
                {
                    // Başka cannonball type varsa otomatik geç
                    var alternativeType = ammoState.CannonballTypes
                        .Where(kvp => kvp.Value >= AMMO_PER_ATTACK)
                        .FirstOrDefault();
                    
                    if (alternativeType.Key == 0)
                    {
                        _logger.LogWarning("Ship {ShipId} has no usable ammunition. Available types: {Types}", 
                            shipId, string.Join(", ", ammoState.CannonballTypes.Select(kvp => $"{kvp.Key}:{kvp.Value}")));
                        return AmmoCheckResult.Failed("No usable ammunition");
                    }
                    
                    ammoState.SelectedCannonballType = alternativeType.Key;
                    _logger.LogDebug("Switched to cannonball type {Type} for ship {ShipId}", 
                        alternativeType.Key, shipId);
                }

                // Ammo consume
                ammoState.CannonballTypes[ammoState.SelectedCannonballType] -= AMMO_PER_ATTACK;
                ammoState.CurrentAmmo -= AMMO_PER_ATTACK;
                ammoState.LastReloadTime = DateTime.UtcNow;
                ammoState.IsReloading = true;

                _logger.LogDebug("Consumed ammo for ship {ShipId}. Remaining: {RemainingAmmo}, SelectedType: {SelectedType}", 
                    shipId, ammoState.CurrentAmmo, ammoState.SelectedCannonballType);

                // Redis'e kaydet
                await SaveShipAmmoStateAsync(ammoState);

                // Database'e sync (async)
                _ = Task.Run(async () => await SyncAmmoToDatabase(shipId, ammoState));

                // Gülle bonuslarını Redis'ten al
                var cannonballBonuses = await GetCannonballBonusesFromRedisAsync(ammoState.SelectedCannonballType);

                return AmmoCheckResult.Success(new AmmoConsumeData
                {
                    CannonballTypeUsed = ammoState.SelectedCannonballType,
                    RemainingAmmo = ammoState.CurrentAmmo,
                    TotalAmmo = ammoState.TotalAmmo,
                    CannonballBonuses = cannonballBonuses,
                    ReloadTimeSeconds = RELOAD_TIME_SECONDS
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking/consuming ammo for ship {ShipId}", shipId);
                return AmmoCheckResult.Failed("Internal error");
            }
        }

        /// <summary>
        /// Redis'ten cannonball bonuslarını getirir
        /// </summary>
        private async Task<CannonballBonuses> GetCannonballBonusesFromRedisAsync(int cannonballCode)
        {
            try
            {
                var statsKey = $"{CANNONBALL_STATS_PREFIX}{cannonballCode}";
                var statsJson = await _redisDb.StringGetAsync(statsKey);

                if (statsJson.HasValue)
                {
                    return JsonSerializer.Deserialize<CannonballBonuses>(statsJson) ?? new CannonballBonuses();
                }

                // Redis'te yoksa database'den al ve cache'le
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var bonuses = await cannonballService.GetCannonballBonusesAsync(cannonballCode);

                // Redis'e cache'le
                var bonusesJson = JsonSerializer.Serialize(bonuses);
                await _redisDb.StringSetAsync(statsKey, bonusesJson, TimeSpan.FromHours(REDIS_EXPIRY_HOURS));

                return bonuses;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cannonball bonuses from Redis for code {Code}", cannonballCode);
                return new CannonballBonuses();
            }
        }

        /// <summary>
        /// Ship'in mevcut ammo durumunu getirir
        /// </summary>
        public async Task<AmmoStatus?> GetAmmoStatus(Guid shipId)
        {
            var ammoState = await GetShipAmmoStateAsync(shipId);
            if (ammoState == null)
                return null;

            // Reload kontrolü - reload süresi geçmişse IsReloading'i false yap
            if (ammoState.IsReloading)
            {
                var reloadTimeRemaining = RELOAD_TIME_SECONDS - (DateTime.UtcNow - ammoState.LastReloadTime).TotalSeconds;
                if (reloadTimeRemaining <= 0)
                {
                    ammoState.IsReloading = false;
                    await SaveShipAmmoStateAsync(ammoState);
                }
            }

            var finalReloadTimeRemaining = ammoState.IsReloading
                ? Math.Max(0, RELOAD_TIME_SECONDS - (DateTime.UtcNow - ammoState.LastReloadTime).TotalSeconds)
                : 0;

            return new AmmoStatus
            {
                ShipId = shipId,
                CurrentAmmo = ammoState.CurrentAmmo,
                TotalAmmo = ammoState.TotalAmmo,
                MaxCapacity = ammoState.MaxCapacity,
                SelectedCannonballType = ammoState.SelectedCannonballType,
                CannonballTypes = ammoState.CannonballTypes.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                IsReloading = ammoState.IsReloading,
                ReloadTimeRemaining = finalReloadTimeRemaining,
                AmmoPercentage = ammoState.TotalAmmo > 0 ? (float)ammoState.CurrentAmmo / ammoState.TotalAmmo * 100 : 0
            };
        }

        /// <summary>
        /// Cannonball type değiştirir
        /// </summary>
        public async Task<bool> ChangeCannonballTypeAsync(Guid shipId, int newCannonballTypeId)
        {
            try
            {
                var ammoState = await GetShipAmmoStateAsync(shipId);
                if (ammoState == null)
                    return false;

                if (!ammoState.CannonballTypes.ContainsKey(newCannonballTypeId))
                    return false;

                if (ammoState.CannonballTypes[newCannonballTypeId] <= 0)
                    return false;

                ammoState.SelectedCannonballType = newCannonballTypeId;
                await SaveShipAmmoStateAsync(ammoState);

                _logger.LogDebug("Changed cannonball type to {Type} for ship {ShipId}",
                    newCannonballTypeId, shipId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing cannonball type for ship {ShipId}", shipId);
                return false;
            }
        }

        /// <summary>
        /// Ammo reload işlemi
        /// </summary>
        public async Task<bool> ReloadAmmoAsync(Guid shipId)
        {
            try
            {
                var ammoState = await GetShipAmmoStateAsync(shipId);
                if (ammoState == null)
                    return false;

                // Eğer reload süresi geçmişse hemen reload yap
                if (ammoState.IsReloading)
                {
                    var reloadTimeRemaining = RELOAD_TIME_SECONDS - (DateTime.UtcNow - ammoState.LastReloadTime).TotalSeconds;
                    if (reloadTimeRemaining > 0)
                    {
                        _logger.LogDebug("Ship {ShipId} is still reloading. {TimeRemaining:F1}s remaining", 
                            shipId, reloadTimeRemaining);
                        return false;
                    }
                }

                // Full reload yap
                ammoState.CurrentAmmo = ammoState.TotalAmmo;
                ammoState.IsReloading = false;
                ammoState.LastReloadTime = DateTime.UtcNow;

                await SaveShipAmmoStateAsync(ammoState);

                _logger.LogDebug("Reloaded ammo for ship {ShipId}: {CurrentAmmo}", shipId, ammoState.CurrentAmmo);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reloading ammo for ship {ShipId}", shipId);
                return false;
            }
        }

        /// <summary>
        /// Ammo inventory'sini refresh eder
        /// </summary>
        public async Task RefreshAmmoInventoryAsync(Guid shipId)
        {
            try
            {
                // Redis'ten sil
                var ammoKey = $"{AMMO_PREFIX}{shipId}";
                await _redisDb.KeyDeleteAsync(ammoKey);

                // Yeniden initialize et
                await InitializeShipAmmoAsync(shipId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing ammo inventory for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Ammo state'ini database'e sync eder
        /// </summary>
        private async Task SyncAmmoToDatabase(Guid shipId, ShipAmmoState ammoState)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();

                foreach (var cannonballType in ammoState.CannonballTypes)
                {
                    await cannonballService.UpdateShipCannonballQuantityAsync(
                        shipId, cannonballType.Key, cannonballType.Value);
                }

                _logger.LogDebug("Synced ammo to database for ship {ShipId}: {TotalAmmo}",
                    shipId, ammoState.TotalAmmo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing ammo to database for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Ship disconnected olduğunda ammo state'ini temizler
        /// </summary>
        public async Task RemoveShipAmmoState(Guid shipId)
        {
            try
            {
                var ammoKey = $"{AMMO_PREFIX}{shipId}";
                await _redisDb.KeyDeleteAsync(ammoKey);
                _logger.LogDebug("Removed ammo state for ship {ShipId}", shipId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing ammo state for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Tüm cannonball tiplerini Redis'e cache'ler (API başlangıcında çağrılır)
        /// </summary>
        public async Task CacheAllCannonballTypesAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();

                var cannonballTypes = await cannonballService.GetAllCannonballTypesAsync();

                foreach (var cannonballType in cannonballTypes)
                {
                    var statsKey = $"{CANNONBALL_STATS_PREFIX}{cannonballType.Code}";
                    var typeKey = $"{CANNONBALL_TYPES_PREFIX}{cannonballType.Code}";

                    // Stats'ları cache'le
                    var bonuses = await cannonballService.GetCannonballBonusesAsync(cannonballType.Code);
                    var bonusesJson = JsonSerializer.Serialize(bonuses);
                    await _redisDb.StringSetAsync(statsKey, bonusesJson, TimeSpan.FromHours(REDIS_EXPIRY_HOURS));

                    // Type bilgilerini cache'le
                    var typeJson = JsonSerializer.Serialize(cannonballType);
                    await _redisDb.StringSetAsync(typeKey, typeJson, TimeSpan.FromHours(REDIS_EXPIRY_HOURS));
                }

                _logger.LogInformation("Cached {Count} cannonball types to Redis", cannonballTypes.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error caching cannonball types to Redis");
            }
        }

        /// <summary>
        /// Ammo statistics
        /// </summary>
        public async Task<AmmoStatistics> GetAmmoStatistics()
        {
            try
            {
                var ammoKeys = await _redisDb.ExecuteAsync("KEYS", $"{AMMO_PREFIX}*");
                var totalShips = ((RedisResult[])ammoKeys).Length;

                var totalAmmo = 0;
                var shipsReloading = 0;

                foreach (var key in (RedisResult[])ammoKeys)
                {
                    var ammoJson = await _redisDb.StringGetAsync((string)key);
                    if (ammoJson.HasValue)
                    {
                        var ammoState = JsonSerializer.Deserialize<ShipAmmoState>(ammoJson);
                        if (ammoState != null)
                        {
                            totalAmmo += ammoState.CurrentAmmo;
                            if (ammoState.IsReloading)
                                shipsReloading++;
                        }
                    }
                }

                var averageAmmo = totalShips > 0 ? (float)totalAmmo / totalShips : 0;

                return new AmmoStatistics
                {
                    TotalTrackedShips = totalShips,
                    TotalAmmo = totalAmmo,
                    AverageAmmoPerShip = averageAmmo,
                    ShipsCurrentlyReloading = shipsReloading,
                    ReloadTimeSeconds = RELOAD_TIME_SECONDS,
                    AmmoPerAttack = AMMO_PER_ATTACK
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ammo statistics");
                return new AmmoStatistics();
            }
        }
    }

    #region Supporting Classes

    public class ShipAmmoState
    {
        public Guid ShipId { get; set; }
        public int CurrentAmmo { get; set; }
        public int TotalAmmo { get; set; }
        public int MaxCapacity { get; set; }
        public Dictionary<int, int> CannonballTypes { get; set; } = new();
        public int SelectedCannonballType { get; set; }
        public DateTime LastReloadTime { get; set; }
        public bool IsReloading { get; set; }
    }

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

    public class AmmoStatus
    {
        public Guid ShipId { get; set; }
        public int CurrentAmmo { get; set; }
        public int TotalAmmo { get; set; }
        public int MaxCapacity { get; set; }
        public int SelectedCannonballType { get; set; }
        public Dictionary<int, int> CannonballTypes { get; set; } = new();
        public bool IsReloading { get; set; }
        public double ReloadTimeRemaining { get; set; }
        public float AmmoPercentage { get; set; }
    }

    public class AmmoStatistics
    {
        public int TotalTrackedShips { get; set; }
        public int TotalAmmo { get; set; }
        public float AverageAmmoPerShip { get; set; }
        public int ShipsCurrentlyReloading { get; set; }
        public double ReloadTimeSeconds { get; set; }
        public int AmmoPerAttack { get; set; }
    }

    #endregion
}