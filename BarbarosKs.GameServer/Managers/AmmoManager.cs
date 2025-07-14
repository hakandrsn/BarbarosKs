using System.Collections.Concurrent;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.GameServer.Managers
{
    /// <summary>
    /// Ammo/Gülle sistemi yöneticisi
    /// Space attack için gülle kullanımı ve yönetimi
    /// IServiceScopeFactory pattern kullanır (MMO architecture için)
    /// </summary>
    public class AmmoManager
    {
        private readonly ILogger<AmmoManager> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly GameWorld _gameWorld;

        // Ammo tracking
        private readonly ConcurrentDictionary<Guid, ShipAmmoState> _shipAmmoStates = new();
        
        // Ammo configuration
        private const int DEFAULT_AMMO_CAPACITY = 100;
        private const int AMMO_PER_ATTACK = 1;
        private const double RELOAD_TIME_SECONDS = 3.0;

        public AmmoManager(
            ILogger<AmmoManager> logger, 
            IServiceScopeFactory scopeFactory,
            GameWorld gameWorld)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _gameWorld = gameWorld ?? throw new ArgumentNullException(nameof(gameWorld));
        }

        /// <summary>
        /// Ship'in ammo durumunu başlatır
        /// </summary>
        public async Task InitializeShipAmmoAsync(Guid shipId)
        {
            try
            {
                // Scope yaratıp scoped servisleri al
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                
                // Ship'in inventory'sinden gülle verilerini al
                var cannonballInventory = await cannonballService.GetShipCannonballInventoryAsync(shipId);

                var shipCannonballInventoryDtos = cannonballInventory as ShipCannonballInventoryDto[] ?? cannonballInventory.ToArray();
                var ammoState = new ShipAmmoState
                {
                    ShipId = shipId,
                    TotalAmmo = shipCannonballInventoryDtos.Sum(cb => cb.Quantity),
                    CurrentAmmo = shipCannonballInventoryDtos.Sum(cb => cb.Quantity),
                    CannonballTypes = shipCannonballInventoryDtos.ToDictionary(cb => cb.CannonballCode, cb => cb.Quantity),
                    SelectedCannonballType = shipCannonballInventoryDtos.FirstOrDefault()?.CannonballCode ?? 0,
                    LastReloadTime = DateTime.UtcNow,
                    IsReloading = false,
                    MaxCapacity = DEFAULT_AMMO_CAPACITY
                };

                _shipAmmoStates.TryAdd(shipId, ammoState);
                
                _logger.LogDebug("Initialized ammo for ship {ShipId}: {CurrentAmmo}/{TotalAmmo}", 
                    shipId, ammoState.CurrentAmmo, ammoState.TotalAmmo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing ammo for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Space attack için ammo kullanımını kontrol eder
        /// </summary>
        public async Task<AmmoCheckResult> CheckAndConsumeAmmoAsync(Guid shipId, string attackType = "space")
        {
            try
            {
                if (!_shipAmmoStates.TryGetValue(shipId, out var ammoState))
                {
                    await InitializeShipAmmoAsync(shipId);
                    if (!_shipAmmoStates.TryGetValue(shipId, out ammoState))
                    {
                        return AmmoCheckResult.Failed("Ammo state not found");
                    }
                }

                // Reload kontrolü
                if (ammoState.IsReloading)
                {
                    var reloadTimeRemaining = RELOAD_TIME_SECONDS - (DateTime.UtcNow - ammoState.LastReloadTime).TotalSeconds;
                    if (reloadTimeRemaining > 0)
                    {
                        return AmmoCheckResult.Failed($"Reloading... {reloadTimeRemaining:F1}s remaining");
                    }
                    else
                    {
                        ammoState.IsReloading = false;
                    }
                }

                // Ammo kontrolü
                if (ammoState.CurrentAmmo < AMMO_PER_ATTACK)
                {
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

                // Database'e sync (async)
                _ = Task.Run(async () => await SyncAmmoToDatabase(shipId, ammoState));

                // Gülle bonuslarını al
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var cannonballBonuses = await cannonballService.GetCannonballBonusesAsync(ammoState.SelectedCannonballType);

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
        /// Ship'in mevcut ammo durumunu getirir
        /// </summary>
        public AmmoStatus? GetAmmoStatus(Guid shipId)
        {
            if (!_shipAmmoStates.TryGetValue(shipId, out var ammoState))
                return null;

            var reloadTimeRemaining = ammoState.IsReloading ? 
                Math.Max(0, RELOAD_TIME_SECONDS - (DateTime.UtcNow - ammoState.LastReloadTime).TotalSeconds) : 0;

            return new AmmoStatus
            {
                ShipId = shipId,
                CurrentAmmo = ammoState.CurrentAmmo,
                TotalAmmo = ammoState.TotalAmmo,
                MaxCapacity = ammoState.MaxCapacity,
                SelectedCannonballType = ammoState.SelectedCannonballType,
                CannonballTypes = ammoState.CannonballTypes.ToDictionary(kvp => kvp.Key, kvp => kvp.Value),
                IsReloading = ammoState.IsReloading,
                ReloadTimeRemaining = reloadTimeRemaining,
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
                if (!_shipAmmoStates.TryGetValue(shipId, out var ammoState))
                    return false;

                if (!ammoState.CannonballTypes.ContainsKey(newCannonballTypeId))
                    return false;

                if (ammoState.CannonballTypes[newCannonballTypeId] <= 0)
                    return false;

                ammoState.SelectedCannonballType = newCannonballTypeId;
                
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
                if (!_shipAmmoStates.TryGetValue(shipId, out var ammoState))
                    return false;

                // Full reload yap
                ammoState.CurrentAmmo = ammoState.TotalAmmo;
                ammoState.IsReloading = false;
                ammoState.LastReloadTime = DateTime.UtcNow;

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
                _shipAmmoStates.TryRemove(shipId, out _);
                await InitializeShipAmmoAsync(shipId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing ammo inventory for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Database ile sync
        /// </summary>
        private async Task SyncAmmoToDatabase(Guid shipId, ShipAmmoState ammoState)
        {
            try
            {
                // Her gülle tipi için inventory'yi güncelle
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                foreach (var cannonballType in ammoState.CannonballTypes)
                {
                    await cannonballService.UpdateShipCannonballQuantityAsync(
                        shipId, cannonballType.Key, cannonballType.Value);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing ammo to database for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Ship disconnected olduğunda ammo state'ini temizler
        /// </summary>
        public void RemoveShipAmmoState(Guid shipId)
        {
            _shipAmmoStates.TryRemove(shipId, out _);
            _logger.LogDebug("Removed ammo state for ship {ShipId}", shipId);
        }

        /// <summary>
        /// Ammo statistics
        /// </summary>
        public AmmoStatistics GetAmmoStatistics()
        {
            var totalShips = _shipAmmoStates.Count;
            var totalAmmo = _shipAmmoStates.Values.Sum(state => state.CurrentAmmo);
            var averageAmmo = totalShips > 0 ? (float)totalAmmo / totalShips : 0;
            var shipsReloading = _shipAmmoStates.Values.Count(state => state.IsReloading);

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