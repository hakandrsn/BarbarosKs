using System.Collections.Concurrent;
using System.Text.Json;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.stats;
using BarbarosKs.Shared.Enums;
using BarbarosKs.WebAPI.Redis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using StatsBonusDto = BarbarosKs.Shared.DTOs.stats.StatsBonusDto;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// MMO oyunu için real-time ship stats yönetimi
    /// Redis caching ve performans optimizasyonu ile
    /// IServiceScopeFactory pattern kullanır (MMO architecture için)
    /// </summary>
    public class ShipStatsManager
    {
        private readonly ILogger<ShipStatsManager> _logger;
        private readonly RedisManager _redisManager;
        private readonly IServiceScopeFactory _scopeFactory;

        // Memory cache for frequently accessed stats
        private readonly ConcurrentDictionary<Guid, CachedShipStats> _statsCache = new();

        // Performance monitoring
        private readonly ConcurrentDictionary<Guid, ShipStatsMetrics> _performanceMetrics = new();

        public ShipStatsManager(
            ILogger<ShipStatsManager> logger,
            RedisManager redisManager,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _redisManager = redisManager ?? throw new ArgumentNullException(nameof(redisManager));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        /// <summary>
        /// Ship'in güncel statslarını hesaplar (crew, equipment, cannonball bonusları dahil)
        /// </summary>
        public async Task<ShipStatsDto> GetRealTimeStatsAsync(Guid shipId)
        {
            try
            {
                // Cache kontrolü (1 saniye)
                if (_statsCache.TryGetValue(shipId, out var cachedStats) &&
                    DateTime.UtcNow - cachedStats.LastCalculated < TimeSpan.FromSeconds(1))
                {
                    return cachedStats.Stats;
                }

                // Redis'ten kontrol et
                var redisKey = RedisKeyManager.GetShipStatsKey(shipId);
                var redisStats = await _redisManager.GetAsync<ShipStatsDto>(redisKey);

                if (redisStats != null)
                {
                    // Memory cache'e al
                    _statsCache.TryAdd(shipId, new CachedShipStats
                    {
                        Stats = redisStats,
                        LastCalculated = DateTime.UtcNow
                    });
                    return redisStats;
                }

                // Fresh calculation
                var stats = await CalculateFullStatsAsync(shipId);

                // Cache'e kaydet
                _statsCache.TryAdd(shipId, new CachedShipStats
                {
                    Stats = stats,
                    LastCalculated = DateTime.UtcNow
                });

                // Redis'e kaydet (5 dakika TTL)
                await _redisManager.SetAsync(redisKey, stats, TimeSpan.FromMinutes(5));

                return stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating real-time stats for ship {ShipId}", shipId);
                throw;
            }
        }

        /// <summary>
        /// Ship'in tam statslarını hesaplar (tüm bonuslar dahil)
        /// MMO pattern: Her calculation için yeni scope yaratır
        /// </summary>
        private async Task<ShipStatsDto> CalculateFullStatsAsync(Guid shipId)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                // Scope yaratıp scoped servisleri al
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
                var crewService = scope.ServiceProvider.GetRequiredService<ICrewService>();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var itemService = scope.ServiceProvider.GetRequiredService<IItemService>();

                // Ship'i veritabanından çek (base stats için)
                var ship = await context.Ships.FirstOrDefaultAsync(s => s.Id == shipId);
                if (ship == null)
                {
                    throw new InvalidOperationException($"Ship not found: {shipId}");
                }

                // Paralel olarak tüm bonusları hesapla
                var crewTask = CalculateCrewBonusesAsync(shipId, crewService);
                var equipmentTask = CalculateEquipmentBonusesAsync(shipId, itemService);
                var cannonballTask = CalculateCannonballBonusesAsync(shipId, cannonballService);

                await Task.WhenAll(crewTask, equipmentTask, cannonballTask);

                var crewBonuses = await crewTask;
                var equipmentBonuses = await equipmentTask;
                var cannonballBonuses = await cannonballTask;

                // Base stats + all bonuses
                var finalStats = new ShipStatsDto
                {
                    ShipId = shipId,
                    LastCalculated = DateTime.UtcNow,

                    // Final stats (base + bonuses)
                    AttackPower = CalculateFinalStat(ship.AttackPower, crewBonuses.AttackPower,
                        equipmentBonuses.AttackPower,
                        cannonballBonuses.AttackPower),
                    Armor = CalculateFinalStat(ship.Armor, crewBonuses.Armor, equipmentBonuses.Armor,
                        cannonballBonuses.Armor),
                    Speed = CalculateFinalStat(ship.Speed, crewBonuses.Speed, equipmentBonuses.Speed,
                        cannonballBonuses.Speed),
                    Maneuverability = CalculateFinalStat(ship.Maneuverability, crewBonuses.Maneuverability,
                        equipmentBonuses.Maneuverability, cannonballBonuses.Maneuverability),
                    HitRate = CalculateFinalStat(ship.HitRate, crewBonuses.HitRate, equipmentBonuses.HitRate,
                        cannonballBonuses.HitRate),
                    CriticalHitChance = CalculateFinalStat(ship.CriticalHitChance, crewBonuses.CriticalHitChance,
                        equipmentBonuses.CriticalHitChance, cannonballBonuses.CriticalHitChance),
                                    CriticalHitMultiplier = CalculateFinalStat(ship.CriticalHitMultiplier, crewBonuses.CriticalHitMultiplier,
                    equipmentBonuses.CriticalHitMultiplier, cannonballBonuses.CriticalHitMultiplier),
                    Cooldown = CalculateFinalStat(ship.Cooldown, crewBonuses.Cooldown, equipmentBonuses.Cooldown,
                        cannonballBonuses.Cooldown),
                    // Bonus breakdown
                    CrewBonuses = crewBonuses,
                    EquipmentBonuses = equipmentBonuses,
                    CannonballBonuses = cannonballBonuses
                };

                // Performance metrics
                RecordPerformanceMetrics(shipId, stopwatch.ElapsedMilliseconds);

                return finalStats;
            }
            finally
            {
                stopwatch.Stop();
            }
        }

        private async Task<StatsBonusDto> CalculateCrewBonusesAsync(Guid shipId, ICrewService crewService)
        {
            try
            {
                var crewBonuses = await crewService.GetTotalCrewBonusesAsync(shipId);

                return new StatsBonusDto
                {
                    AttackPower = crewBonuses.TotalAttackPower,
                    Armor = crewBonuses.TotalArmor,
                    Speed = crewBonuses.TotalSpeed,
                    Maneuverability = crewBonuses.TotalManeuverability,
                    HitRate = crewBonuses.TotalHitRate,
                    CriticalHitChance = crewBonuses.TotalCriticalHitChance,
                    CriticalHitMultiplier = crewBonuses.TotalCriticalHitMultiplier,
                    Cooldown = crewBonuses.TotalCooldown
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating crew bonuses for ship {ShipId}", shipId);
                return new StatsBonusDto();
            }
        }

        private async Task<StatsBonusDto> CalculateEquipmentBonusesAsync(Guid shipId, IItemService itemService)
        {
            try
            {
                var equipmentBonuses = await itemService.GetShipEquipmentBonusesAsync(shipId);
                return equipmentBonuses;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating equipment bonuses for ship {ShipId}", shipId);
                return new StatsBonusDto();
            }
        }

        private async Task<StatsBonusDto> CalculateCannonballBonusesAsync(Guid shipId,
            ICannonballService cannonballService)
        {
            try
            {
                var cannonballBonuses = await cannonballService.GetShipCannonballBonusesAsync(shipId);

                return new StatsBonusDto // TO DO burası yanlış düzelt
                {
                    AttackPower = cannonballBonuses.DamageBonus,
                    HitRate = cannonballBonuses.AccuracyBonus,
                    CriticalHitChance = cannonballBonuses.CriticalChanceBonus,
                    CriticalHitMultiplier = cannonballBonuses.DamageBonus, // Cannonball critical multiplier bonusu
                    Cooldown = cannonballBonuses.Cooldown
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating cannonball bonuses for ship {ShipId}", shipId);
                return new StatsBonusDto();
            }
        }

        private void RecordPerformanceMetrics(Guid shipId, long calculationTimeMs)
        {
            _performanceMetrics.AddOrUpdate(shipId,
                new ShipStatsMetrics
                {
                    ShipId = shipId,
                    TotalCalculations = 1,
                    TotalCalculationTime = calculationTimeMs,
                    LastCalculationTime = calculationTimeMs,
                    AverageCalculationTime = calculationTimeMs
                },
                (key, existing) =>
                {
                    existing.TotalCalculations++;
                    existing.TotalCalculationTime += calculationTimeMs;
                    existing.LastCalculationTime = calculationTimeMs;
                    existing.AverageCalculationTime = existing.TotalCalculationTime / existing.TotalCalculations;
                    return existing;
                });
        }

        public ShipStatsMetrics? GetPerformanceMetrics(Guid shipId)
        {
            return _performanceMetrics.TryGetValue(shipId, out var metrics) ? metrics : null;
        }

        private static float CalculateFinalStat(float baseValue, params float[] bonuses)
        {
            return baseValue + bonuses.Sum();
        }


        #region Stats Invalidation System

        /// <summary>
        /// Belirli bir ship'in stats cache'ini invalid eder
        /// Kullanıcı equipment/crew değiştirdiğinde çağrılır
        /// </summary>
        public async Task InvalidateShipStatsAsync(Guid shipId, string reason = "Manual invalidation")
        {
            try
            {
                // Memory cache'ten temizle
                _statsCache.TryRemove(shipId, out _);
                _performanceMetrics.TryRemove(shipId, out _);

                // Redis'ten temizle
                var redisKey = RedisKeyManager.GetShipStatsKey(shipId);
                await _redisManager.DeleteAsync(redisKey);

                _logger.LogInformation("✅ Ship stats invalidated: {ShipId}, Reason: {Reason}", shipId, reason);

                // İsteğe bağlı: Yeni stats'ları pre-calculate et (performance için)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await GetRealTimeStatsAsync(shipId);
                        _logger.LogDebug("📊 Ship stats pre-calculated after invalidation: {ShipId}", shipId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "⚠️ Failed to pre-calculate stats after invalidation: {ShipId}", shipId);
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error invalidating ship stats: {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Bir player'ın tüm ship'lerinin stats'ını invalid eder
        /// </summary>
        public async Task InvalidatePlayerShipsAsync(Guid playerId, string reason = "Player ships invalidation")
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                // Player'ın tüm ship'lerini bul
                var playerShipIds = await context.Ships
                    .Where(s => s.PlayerId == playerId)
                    .Select(s => s.Id)
                    .ToListAsync();

                // Her ship için invalidation yap
                var tasks = playerShipIds.Select(shipId =>
                    InvalidateShipStatsAsync(shipId, $"{reason} (Player: {playerId})"));

                await Task.WhenAll(tasks);

                _logger.LogInformation("✅ All player ships invalidated: {PlayerId}, Count: {Count}, Reason: {Reason}",
                    playerId, playerShipIds.Count, reason);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error invalidating player ships: {PlayerId}", playerId);
            }
        }

        /// <summary>
        /// Bulk invalidation - multiple ships
        /// </summary>
        public async Task InvalidateMultipleShipsAsync(Guid[] shipIds, string reason = "Bulk invalidation")
        {
            try
            {
                var tasks = shipIds.Select(shipId =>
                    InvalidateShipStatsAsync(shipId, $"{reason} (Bulk operation)"));

                await Task.WhenAll(tasks);

                _logger.LogInformation("✅ Bulk ship invalidation completed: {Count} ships, Reason: {Reason}",
                    shipIds.Length, reason);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error in bulk ship invalidation: {Count} ships", shipIds.Length);
            }
        }

        /// <summary>
        /// Equipment değişikliğinde stats invalidation
        /// </summary>
        public async Task OnEquipmentChangedAsync(Guid shipId, string equipmentAction, int itemCode)
        {
            await InvalidateShipStatsAsync(shipId, $"Equipment {equipmentAction}: Item {itemCode}");
        }

        /// <summary>
        /// Crew değişikliğinde stats invalidation
        /// </summary>
        public async Task OnCrewChangedAsync(Guid shipId, string crewAction, int crewTypeId)
        {
            await InvalidateShipStatsAsync(shipId, $"Crew {crewAction}: Type {crewTypeId}");
        }

        /// <summary>
        /// Cannonball değişikliğinde stats invalidation
        /// </summary>
        public async Task OnCannonballChangedAsync(Guid shipId, int newCannonballCode)
        {
            await InvalidateShipStatsAsync(shipId, $"Cannonball changed to: {newCannonballCode}");
        }

        /// <summary>
        /// Ship level up'ında stats invalidation
        /// </summary>
        public async Task OnShipLevelUpAsync(Guid shipId, int newLevel)
        {
            await InvalidateShipStatsAsync(shipId, $"Level up to: {newLevel}");
        }

        #endregion

        #region Incremental Stats Update System (Performance Optimized)

        /// <summary>
        /// Equipment değişikliğinde sadece equipment bonuslarını günceller
        /// Full recalculation yapmaz - PERFORMANCE OPTIMIZED
        /// </summary>
        public async Task UpdateEquipmentBonusesAsync(Guid shipId, string equipmentAction, int itemCode)
        {
            try
            {
                // Mevcut stats'ları al
                var currentStats = await GetRealTimeStatsAsync(shipId);
                
                // Sadece equipment bonuslarını yeniden hesapla
                using var scope = _scopeFactory.CreateScope();
                var itemService = scope.ServiceProvider.GetRequiredService<IItemService>();
                var newEquipmentBonuses = await CalculateEquipmentBonusesAsync(shipId, itemService);
                
                // Mevcut stats'ta sadece equipment kısmını güncelle
                currentStats.EquipmentBonuses = newEquipmentBonuses;
                currentStats.LastCalculated = DateTime.UtcNow;
                
                // Base stats'ları al (ship entity'den)
                var ship = await GetShipEntityAsync(shipId);
                if (ship == null) return;
                
                // Final stats'ları yeniden hesapla (incremental)
                await RecalculateFinalStatsAsync(shipId, currentStats);

                // Cache'leri güncelle (memory + Redis)
                await UpdateStatsCache(shipId, currentStats);

                _logger.LogInformation("⚡ Equipment bonuses updated incrementally: {ShipId}, Action: {Action}, Item: {ItemCode}", 
                    shipId, equipmentAction, itemCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating equipment bonuses incrementally: {ShipId}", shipId);
                // Fallback: Full invalidation
                await InvalidateShipStatsAsync(shipId, $"Incremental update failed, fallback - Equipment {equipmentAction}: {itemCode}");
            }
        }

        /// <summary>
        /// Crew değişikliğinde sadece crew bonuslarını günceller
        /// </summary>
        public async Task UpdateCrewBonusesAsync(Guid shipId, string crewAction, int crewTypeId)
        {
            try
            {
                var currentStats = await GetRealTimeStatsAsync(shipId);
                
                using var scope = _scopeFactory.CreateScope();
                var crewService = scope.ServiceProvider.GetRequiredService<ICrewService>();
                var newCrewBonuses = await CalculateCrewBonusesAsync(shipId, crewService);
                
                currentStats.CrewBonuses = newCrewBonuses;
                currentStats.LastCalculated = DateTime.UtcNow;
                
                // Final stats'ları recalculate et
                await RecalculateFinalStatsAsync(shipId, currentStats);
                await UpdateStatsCache(shipId, currentStats);

                _logger.LogInformation("⚡ Crew bonuses updated incrementally: {ShipId}, Action: {Action}, CrewType: {CrewTypeId}", 
                    shipId, crewAction, crewTypeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating crew bonuses incrementally: {ShipId}", shipId);
                await InvalidateShipStatsAsync(shipId, $"Incremental update failed, fallback - Crew {crewAction}: {crewTypeId}");
            }
        }

        /// <summary>
        /// Cannonball değişikliğinde sadece cannonball bonuslarını günceller
        /// </summary>
        public async Task UpdateCannonballBonusesAsync(Guid shipId, int newCannonballCode)
        {
            try
            {
                var currentStats = await GetRealTimeStatsAsync(shipId);
                
                using var scope = _scopeFactory.CreateScope();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var newCannonballBonuses = await CalculateCannonballBonusesAsync(shipId, cannonballService);
                
                currentStats.CannonballBonuses = newCannonballBonuses;
                currentStats.LastCalculated = DateTime.UtcNow;
                
                // Final stats'ları recalculate et
                await RecalculateFinalStatsAsync(shipId, currentStats);
                await UpdateStatsCache(shipId, currentStats);

                _logger.LogInformation("⚡ Cannonball bonuses updated incrementally: {ShipId}, NewCannonball: {CannonballCode}", 
                    shipId, newCannonballCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating cannonball bonuses incrementally: {ShipId}", shipId);
                await InvalidateShipStatsAsync(shipId, $"Incremental update failed, fallback - Cannonball: {newCannonballCode}");
            }
        }

        #endregion

        #region Helper Methods for Incremental Updates

        private async Task<Ship?> GetShipEntityAsync(Guid shipId)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
            return await context.Ships.FirstOrDefaultAsync(s => s.Id == shipId);
        }

        private async Task RecalculateFinalStatsAsync(Guid shipId, ShipStatsDto stats)
        {
            var ship = await GetShipEntityAsync(shipId);
            if (ship == null) return;

            stats.AttackPower = CalculateFinalStat(ship.AttackPower, 
                stats.CrewBonuses.AttackPower, stats.EquipmentBonuses.AttackPower, stats.CannonballBonuses.AttackPower);
            stats.Armor = CalculateFinalStat(ship.Armor,
                stats.CrewBonuses.Armor, stats.EquipmentBonuses.Armor, stats.CannonballBonuses.Armor);
            stats.Speed = CalculateFinalStat(ship.Speed,
                stats.CrewBonuses.Speed, stats.EquipmentBonuses.Speed, stats.CannonballBonuses.Speed);
            stats.Maneuverability = CalculateFinalStat(ship.Maneuverability,
                stats.CrewBonuses.Maneuverability, stats.EquipmentBonuses.Maneuverability, stats.CannonballBonuses.Maneuverability);
            stats.HitRate = CalculateFinalStat(ship.HitRate,
                stats.CrewBonuses.HitRate, stats.EquipmentBonuses.HitRate, stats.CannonballBonuses.HitRate);
            stats.CriticalHitChance = CalculateFinalStat(ship.CriticalHitChance,
                stats.CrewBonuses.CriticalHitChance, stats.EquipmentBonuses.CriticalHitChance, stats.CannonballBonuses.CriticalHitChance);
            stats.CriticalHitMultiplier = CalculateFinalStat(ship.CriticalHitMultiplier,
                stats.CrewBonuses.CriticalHitMultiplier, stats.EquipmentBonuses.CriticalHitMultiplier, stats.CannonballBonuses.CriticalHitMultiplier);
            stats.Cooldown = CalculateFinalStat(ship.Cooldown,
                stats.CrewBonuses.Cooldown, stats.EquipmentBonuses.Cooldown, stats.CannonballBonuses.Cooldown);
        }

        private async Task UpdateStatsCache(Guid shipId, ShipStatsDto stats)
        {
            // Memory cache güncelle
            _statsCache.AddOrUpdate(shipId, 
                new CachedShipStats { Stats = stats, LastCalculated = DateTime.UtcNow },
                (key, existing) => new CachedShipStats { Stats = stats, LastCalculated = DateTime.UtcNow });

            // Redis cache güncelle
            var redisKey = RedisKeyManager.GetShipStatsKey(shipId);
            await _redisManager.SetAsync(redisKey, stats, TimeSpan.FromMinutes(5));
        }

        #endregion
    }

    #region Supporting Classes

    public class CachedShipStats
    {
        public ShipStatsDto Stats { get; set; } = null!;
        public DateTime LastCalculated { get; set; }
    }

    #endregion
}