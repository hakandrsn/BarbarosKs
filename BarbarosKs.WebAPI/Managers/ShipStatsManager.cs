using System.Collections.Concurrent;
using System.Text.Json;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.stats;
using BarbarosKs.Shared.Enums;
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
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _database;
        private readonly IServiceScopeFactory _scopeFactory;

        // Memory cache for frequently accessed stats
        private readonly ConcurrentDictionary<Guid, CachedShipStats> _statsCache = new();

        // Performance monitoring
        private readonly ConcurrentDictionary<Guid, ShipStatsMetrics> _performanceMetrics = new();

        // Redis keys
        private const string SHIP_STATS_KEY = "ship:stats:{0}";

        public ShipStatsManager(
            ILogger<ShipStatsManager> logger,
            IConnectionMultiplexer redis,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _redis = redis ?? throw new ArgumentNullException(nameof(redis));
            _database = _redis.GetDatabase();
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
                var redisKey = string.Format(SHIP_STATS_KEY, shipId);
                var redisValue = await _database.StringGetAsync(redisKey);

                if (redisValue.HasValue)
                {
                    var redisStats = JsonSerializer.Deserialize<ShipStatsDto>(redisValue);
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
                await _database.StringSetAsync(redisKey, JsonSerializer.Serialize(stats), TimeSpan.FromMinutes(5));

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
                var crewService = scope.ServiceProvider.GetRequiredService<ICrewService>();
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var itemService = scope.ServiceProvider.GetRequiredService<IItemService>();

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
                    AttackPower = CalculateFinalStat(0, crewBonuses.AttackPower, equipmentBonuses.AttackPower,
                        cannonballBonuses.AttackPower),
                    Armor = CalculateFinalStat(0, crewBonuses.Armor, equipmentBonuses.Armor, cannonballBonuses.Armor),
                    Speed = CalculateFinalStat(0, crewBonuses.Speed, equipmentBonuses.Speed, cannonballBonuses.Speed),
                    Maneuverability = CalculateFinalStat(0, crewBonuses.Maneuverability,
                        equipmentBonuses.Maneuverability, cannonballBonuses.Maneuverability),
                    HitRate = CalculateFinalStat(0, crewBonuses.HitRate, equipmentBonuses.HitRate,
                        cannonballBonuses.HitRate),
                    CriticalHitChance = CalculateFinalStat(0, crewBonuses.CriticalHitChance,
                        equipmentBonuses.CriticalHitChance, cannonballBonuses.CriticalHitChance),
                    CriticalHitDamage = CalculateFinalStat(0, crewBonuses.CriticalHitDamage,
                        equipmentBonuses.CriticalHitDamage, cannonballBonuses.CriticalHitDamage),
                    Cooldown = CalculateFinalStat(0, crewBonuses.Cooldown, equipmentBonuses.Cooldown,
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
                    CriticalHitDamage = crewBonuses.TotalCriticalHitDamage,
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
                    CriticalHitDamage = cannonballBonuses.CriticalChanceBonus * cannonballBonuses.DamageBonus,
                    Cooldown = cannonballBonuses.Cooldown
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating cannonball bonuses for ship {ShipId}", shipId);
                return new StatsBonusDto();
            }
        }

        /// <summary>
        /// Ship stats değiştiğinde cache'i invalidate eder
        /// </summary>
        public async Task InvalidateStatsAsync(Guid shipId, string reason = "")
        {
            try
            {
                // Memory cache temizle
                _statsCache.TryRemove(shipId, out _);

                // Redis cache temizle
                var redisKey = string.Format(SHIP_STATS_KEY, shipId);
                await _database.KeyDeleteAsync(redisKey);

                _logger.LogDebug("Ship stats cache invalidated for {ShipId}, reason: {Reason}", shipId, reason);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error invalidating stats cache for ship {ShipId}", shipId);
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
    }

    #region Supporting Classes

    public class CachedShipStats
    {
        public ShipStatsDto Stats { get; set; } = null!;
        public DateTime LastCalculated { get; set; }
    }

 

    #endregion
}