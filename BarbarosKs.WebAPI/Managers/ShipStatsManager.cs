using System.Collections.Concurrent;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Redis;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// MMO oyunu için real-time ship stats yönetimi
    /// Redis caching ve performans optimizasyonu ile
    /// IServiceScopeFactory pattern kullanır (MMO architecture için)
    /// </summary>
    public class ShipStatsManager(
        ILogger<ShipStatsManager> logger,
        RedisManager redisManager,
        IServiceScopeFactory scopeFactory)
    {
        private readonly ILogger<ShipStatsManager> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        private readonly RedisManager _redisManager =
            redisManager ?? throw new ArgumentNullException(nameof(redisManager));

        private readonly IServiceScopeFactory _scopeFactory =
            scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        // Memory cache for frequently accessed stats
        private readonly ConcurrentDictionary<Guid, CachedShipStats> _statsCache = new();

        // Performance monitoring
        private readonly ConcurrentDictionary<Guid, ShipStatsMetrics> _performanceMetrics = new();

        /// <summary>
        /// Ship'in güncel statslarını hesaplar (crew + equipment)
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

                var redisKey = RedisKeyManager.GetShipStatsKey(shipId);
                var redisStats = await _redisManager.GetAsync<ShipStatsDto>(redisKey);

                if (redisStats != null)
                {
                    _statsCache[shipId] = new CachedShipStats { Stats = redisStats, LastCalculated = DateTime.UtcNow };
                    return redisStats;
                }

                // Fresh calculation
                var stats = await CalculateFullStatsAsync(shipId);

                _statsCache[shipId] = new CachedShipStats { Stats = stats, LastCalculated = DateTime.UtcNow };

                // Redis'e kaydet (TTL tekilleştirildi)
                await _redisManager.SetAsync(redisKey, stats, TimeSpan.FromHours(24));

                return stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating real-time stats for ship {ShipId}", shipId);
                return new ShipStatsDto { ShipId = shipId };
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
                // Cannonball bonusları artık ShipStatsDto'ya dahil edilmeyecek

                await Task.WhenAll(crewTask, equipmentTask);

                var crewBonuses = await crewTask;
                var equipmentBonuses = await equipmentTask;

                // Base stats + all bonuses
                var finalStats = new ShipStatsDto
                {
                    ShipId = shipId,
                    LastCalculated = DateTime.UtcNow,

                    // Final stats (base + crew + equipment) — cannonball ETKILERI DAHIL DEĞIL
                    AttackPower = CalculateFinalStat(ship.AttackPower, crewBonuses.AttackPower,
                        equipmentBonuses.AttackPower),
                    Armor = CalculateFinalStat(ship.Armor, crewBonuses.Armor, equipmentBonuses.Armor),
                    Speed = CalculateFinalStat(ship.Speed, crewBonuses.Speed, equipmentBonuses.Speed),
                    Maneuverability = CalculateFinalStat(ship.Maneuverability,
                        crewBonuses.Maneuverability,
                        equipmentBonuses.Maneuverability),
                    HitRate = CalculateFinalStat(ship.HitRate, crewBonuses.HitRate, equipmentBonuses.HitRate),
                    CriticalHitChance = CalculateFinalStat(ship.CriticalHitChance,
                        crewBonuses.CriticalHitChance,
                        equipmentBonuses.CriticalHitChance),
                    CriticalHitMultiplier = CalculateFinalStat(ship.CriticalHitMultiplier,
                        crewBonuses.CriticalHitMultiplier,
                        equipmentBonuses.CriticalHitMultiplier),
                    Cooldown = CalculateFinalStat(ship.Cooldown, crewBonuses.Cooldown, equipmentBonuses.Cooldown),

                    // Yeni alanlar (base + crew + equipment)
                    Range = CalculateFinalStat(ship.Range, crewBonuses.Range, equipmentBonuses.Range),
                    MaxHull = (int)CalculateFinalStat(ship.MaxHull, crewBonuses.MaxHull, equipmentBonuses.MaxHull),
                    CurrentHull = ship.CurrentHull,
                    MaxVigor = (int)CalculateFinalStat(ship.MaxVigor, crewBonuses.MaxVigor, equipmentBonuses.MaxVigor),
                    TradeCapacity = (int)CalculateFinalStat(ship.TradeCapacity, crewBonuses.TradeCapacity,
                        equipmentBonuses.TradeCapacity),
                    ExplorationRange = CalculateFinalStat(ship.ExplorationRange, crewBonuses.ExplorationRange,
                        equipmentBonuses.ExplorationRange),
                    SkillPower = CalculateFinalStat(ship.SkillPower, crewBonuses.SkillPower,
                        equipmentBonuses.SkillPower),
                    SkillCooldownReduction = CalculateFinalStat(ship.SkillCooldownReduction,
                        crewBonuses.SkillCooldownReduction, equipmentBonuses.SkillCooldownReduction),
                    DodgeChance = CalculateFinalStat(ship.DodgeChance, crewBonuses.DodgeChance,
                        equipmentBonuses.DodgeChance),

                    // Healing alanları (base + crew + equipment)
                    HealingPower = CalculateFinalStat(ship.HealingPower, crewBonuses.HealingPower,
                        equipmentBonuses.HealingPower),
                    HealingHitRate = CalculateFinalStat(ship.HealingHitRate, crewBonuses.HealingHitRate,
                        equipmentBonuses.HealingHitRate),
                    HealingCriticalChance = CalculateFinalStat(ship.HealingCriticalChance,
                        crewBonuses.HealingCriticalChance, equipmentBonuses.HealingCriticalChance),
                    HealingCriticalMultiplier = CalculateFinalStat(ship.HealingCriticalMultiplier,
                        crewBonuses.HealingCriticalMultiplier, equipmentBonuses.HealingCriticalMultiplier),
                    HealingRange = CalculateFinalStat(ship.HealingRange, crewBonuses.HealingRange,
                        equipmentBonuses.HealingRange),

                    // Bonus breakdown
                    CrewBonuses = crewBonuses,
                    EquipmentBonuses = equipmentBonuses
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
                    Cooldown = crewBonuses.TotalCooldown,

                    // Extended crew bonuses mapping
                    SkillPower = crewBonuses.TotalSkillPower,
                    SkillCooldownReduction = crewBonuses.TotalSkillCooldownReduction,
                    DodgeChance = crewBonuses.TotalDodgeChance,

                    HealingPower = crewBonuses.TotalHealingPower,
                    HealingHitRate = crewBonuses.TotalHealingHitRate,
                    HealingCriticalChance = crewBonuses.TotalHealingCriticalChance,
                    HealingCriticalMultiplier = crewBonuses.TotalHealingCriticalMultiplier,
                    HealingRange = crewBonuses.TotalHealingRange,

                    MaxHull = crewBonuses.TotalMaxHull,
                    MaxVigor = crewBonuses.TotalMaxVigor,
                    TradeCapacity = crewBonuses.TotalTradeCapacity,
                    ExplorationRange = crewBonuses.TotalExplorationRange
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

        // Cannonball bonus hesaplaması ShipStatsDto kapsamından çıkarıldı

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

                _logger.LogInformation(
                    "⚡ Equipment bonuses updated incrementally: {ShipId}, Action: {Action}, Item: {ItemCode}",
                    shipId, equipmentAction, itemCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating equipment bonuses incrementally: {ShipId}", shipId);
                // Fallback: Full invalidation
                await InvalidateShipStatsAsync(shipId,
                    $"Incremental update failed, fallback - Equipment {equipmentAction}: {itemCode}");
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

                _logger.LogInformation(
                    "⚡ Crew bonuses updated incrementally: {ShipId}, Action: {Action}, CrewType: {CrewTypeId}",
                    shipId, crewAction, crewTypeId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating crew bonuses incrementally: {ShipId}", shipId);
                await InvalidateShipStatsAsync(shipId,
                    $"Incremental update failed, fallback - Crew {crewAction}: {crewTypeId}");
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
                stats.CrewBonuses.AttackPower, stats.EquipmentBonuses.AttackPower);
            stats.Armor = CalculateFinalStat(ship.Armor,
                stats.CrewBonuses.Armor, stats.EquipmentBonuses.Armor);
            stats.Speed = CalculateFinalStat(ship.Speed,
                stats.CrewBonuses.Speed, stats.EquipmentBonuses.Speed);
            stats.Maneuverability = CalculateFinalStat(ship.Maneuverability,
                stats.CrewBonuses.Maneuverability, stats.EquipmentBonuses.Maneuverability);
            stats.HitRate = CalculateFinalStat(ship.HitRate,
                stats.CrewBonuses.HitRate, stats.EquipmentBonuses.HitRate);
            stats.CriticalHitChance = CalculateFinalStat(ship.CriticalHitChance,
                stats.CrewBonuses.CriticalHitChance, stats.EquipmentBonuses.CriticalHitChance);
            stats.CriticalHitMultiplier = CalculateFinalStat(ship.CriticalHitMultiplier,
                stats.CrewBonuses.CriticalHitMultiplier, stats.EquipmentBonuses.CriticalHitMultiplier);
            stats.Cooldown = CalculateFinalStat(ship.Cooldown,
                stats.CrewBonuses.Cooldown, stats.EquipmentBonuses.Cooldown);

            stats.Range = CalculateFinalStat(ship.Range, stats.CrewBonuses.Range, stats.EquipmentBonuses.Range);
            stats.MaxHull =
                (int)CalculateFinalStat(ship.MaxHull, stats.CrewBonuses.MaxHull, stats.EquipmentBonuses.MaxHull);
            stats.MaxVigor = (int)CalculateFinalStat(ship.MaxVigor, stats.CrewBonuses.MaxVigor,
                stats.EquipmentBonuses.MaxVigor);
            stats.TradeCapacity = (int)CalculateFinalStat(ship.TradeCapacity, stats.CrewBonuses.TradeCapacity,
                stats.EquipmentBonuses.TradeCapacity);
            stats.ExplorationRange = CalculateFinalStat(ship.ExplorationRange, stats.CrewBonuses.ExplorationRange,
                stats.EquipmentBonuses.ExplorationRange);
            stats.SkillPower = CalculateFinalStat(ship.SkillPower, stats.CrewBonuses.SkillPower,
                stats.EquipmentBonuses.SkillPower);
            stats.SkillCooldownReduction = CalculateFinalStat(ship.SkillCooldownReduction,
                stats.CrewBonuses.SkillCooldownReduction, stats.EquipmentBonuses.SkillCooldownReduction);
            stats.DodgeChance = CalculateFinalStat(ship.DodgeChance, stats.CrewBonuses.DodgeChance,
                stats.EquipmentBonuses.DodgeChance);
        }

        private async Task UpdateStatsCache(Guid shipId, ShipStatsDto stats)
        {
            // Memory cache güncelle
            _statsCache.AddOrUpdate(shipId,
                new CachedShipStats { Stats = stats, LastCalculated = DateTime.UtcNow },
                (key, existing) => new CachedShipStats { Stats = stats, LastCalculated = DateTime.UtcNow });

            // Redis cache güncelle
            var redisKey = RedisKeyManager.GetShipStatsKey(shipId);
            await _redisManager.SetAsync(redisKey, stats, TimeSpan.FromHours(24));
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