using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Oyuncu stat'larını Redis cache'de yöneten service.
    /// Login'de hesaplar, item değişiminde günceller, oyun sırasında hızlı okur.
    /// </summary>
    public class PlayerStatsService : IPlayerStatsService
    {
        private readonly GameDbContext _context;
        private readonly IDatabase _redisDb;
        private readonly ILogger<PlayerStatsService> _logger;
        private const int CACHE_EXPIRY_HOURS = 24; // 24 saat cache

        public PlayerStatsService(GameDbContext context, IConnectionMultiplexer redis, ILogger<PlayerStatsService> logger)
        {
            _context = context;
            _redisDb = redis.GetDatabase();
            _logger = logger;
        }

        /// <summary>
        /// Oyuncunun tüm stat'larını hesaplayıp Redis'e yazar (Login sırasında çağrılır)
        /// </summary>
        public async Task<PlayerCalculatedStatsDto> CalculateAndCachePlayerStats(Guid playerId, Guid shipId)
        {
            try
            {
                _logger.LogInformation("📊 Player stats hesaplanıyor: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
                
                // Gemi ve equipment'lerini DB'den al
                var ship = await _context.Ships
                    .Include(s => s.Equipment)
                        .ThenInclude(e => e.Item)
                    .Include(s => s.Crew)
                    .Include(s => s.CannonballInventory) // Yeni cannonball sistemi
                        .ThenInclude(ci => ci.CannonballType)
                    .FirstOrDefaultAsync(s => s.Id == shipId && s.PlayerId == playerId);

                if (ship == null)
                {
                    throw new InvalidOperationException($"Ship not found: ShipId={shipId}, PlayerId={playerId}");
                }

                // Cannonball bonusları hesapla
                var cannonballBonuses = ship.GetCannonballBonuses();
                var activeCannonball = ship.GetActiveCannonball();
                var activeCannonballType = activeCannonball?.CannonballType;

                // Tüm stat'ları hesapla
                var calculatedStats = new PlayerCalculatedStatsDto
                {
                    PlayerId = playerId,
                    ShipId = shipId,
                    LastCalculated = DateTime.UtcNow,
                    
                    // Base stats
                    AttackPower = ship.GetTotalAttackPower(),
                    AttackRate = ship.GetTotalAttackRate(), // YENİ: Hesaplanmış saldırı hızı
                    Cooldown = ship.GetTotalCooldown(),
                    Armor = ship.GetTotalArmor(),
                    Speed = ship.GetTotalSpeed(),
                    Maneuverability = ship.GetTotalManeuverability(),
                    CannonPower = ship.GetTotalCannonPower(),
                    HitRate = ship.GetTotalHitRate(),
                    CriticalHitChance = ship.GetTotalCriticalHitChance(),
                    
                    // Other stats
                    MaxHull = ship.GetTotalMaxHull(),
                    MaxVigor = ship.GetTotalMaxVigor(),
                    TradeCapacity = ship.GetTotalTradeCapacity(),
                    ExplorationRange = ship.GetTotalExplorationRange(),
                    Range = ship.GetTotalRange(), // Gülle bonusları dahil

                    // Cannonball Stats (YENİ SİSTEM - CODE BASED)
                    ActiveCannonballTypeId = ship.ActiveCannonballTypeId,
                    ActiveCannonballCode = activeCannonballType?.Code ?? 0, // Unity için code
                    ActiveCannonballTypeName = activeCannonballType?.Name ?? "None",
                    CannonballDamageBonus = cannonballBonuses.DamageBonus,
                    CannonballRangeBonus = cannonballBonuses.RangeBonus,
                    CannonballAccuracyBonus = cannonballBonuses.AccuracyBonus,
                    CannonballCriticalBonus = cannonballBonuses.CriticalChanceBonus,
                    RemainingCannonballs = cannonballBonuses.RemainingCount,
                    HasCannonballs = ship.CanFire(),
                    TotalDamageWithCannonball = ship.GetTotalAttackPower() + cannonballBonuses.DamageBonus,

                    // Unity Prefab Paths (client için) - Code'dan generate edilir
                    CannonballPrefabPath = activeCannonballType?.PrefabPath ?? string.Empty,
                    ProjectilePrefabPath = activeCannonballType?.ProjectilePrefabPath ?? string.Empty,
                    CannonballIconPath = activeCannonballType?.IconPath ?? string.Empty
                };

                // Redis'e kaydet
                await SaveStatsToRedisAsync(calculatedStats);

                _logger.LogInformation("✅ Player stats hesaplandı ve Redis'e kaydedildi: PlayerId={PlayerId}, AttackPower={AttackPower}, ActiveCannonball={ActiveCannonball}, HasCannonballs={HasCannonballs}", 
                    playerId, calculatedStats.AttackPower, calculatedStats.ActiveCannonballTypeName, calculatedStats.HasCannonballs);

                return calculatedStats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Player stats hesaplama hatası: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
                throw;
            }
        }

        /// <summary>
        /// Redis'ten oyuncu stat'larını hızlı okur (Oyun sırasında sürekli çağrılır)
        /// </summary>
        public async Task<PlayerCalculatedStatsDto?> GetCachedPlayerStats(Guid playerId, Guid shipId)
        {
            try
            {
                var cacheKey = GetCacheKey(playerId, shipId);
                var cachedJson = await _redisDb.StringGetAsync(cacheKey);
                
                if (!cachedJson.HasValue)
                {
                    _logger.LogWarning("⚠️ Player stats cache miss: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
                    return null;
                }

                var stats = JsonSerializer.Deserialize<PlayerCalculatedStatsDto>(cachedJson);
                _logger.LogDebug("📖 Player stats cache hit: PlayerId={PlayerId}, AttackRate={AttackRate}", 
                    playerId, stats?.AttackRate);
                
                return stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis cache okuma hatası: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
                return null;
            }
        }

        /// <summary>
        /// Item değişiminde cache'i günceller (Equipment değiştiğinde çağrılır)
        /// </summary>
        public async Task InvalidateAndRecalculateStats(Guid playerId, Guid shipId)
        {
            try
            {
                _logger.LogInformation("🔄 Player stats yeniden hesaplanıyor (item değişimi): PlayerId={PlayerId}, ShipId={ShipId}", 
                    playerId, shipId);
                
                // Cache'i temizle
                await InvalidatePlayerStats(playerId, shipId);
                
                // Yeniden hesapla ve cache'le
                await CalculateAndCachePlayerStats(playerId, shipId);
                
                _logger.LogInformation("✅ Player stats güncellendi: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Player stats güncelleme hatası: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
                throw;
            }
        }

        /// <summary>
        /// Oyuncu logout olduğunda cache'i temizler
        /// </summary>
        public async Task InvalidatePlayerStats(Guid playerId, Guid shipId)
        {
            try
            {
                var cacheKey = GetCacheKey(playerId, shipId);
                await _redisDb.KeyDeleteAsync(cacheKey);
                
                _logger.LogInformation("🗑️ Player stats cache temizlendi: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cache temizleme hatası: PlayerId={PlayerId}, ShipId={ShipId}", playerId, shipId);
            }
        }

        #region Private Methods

        private async Task SaveStatsToRedisAsync(PlayerCalculatedStatsDto stats)
        {
            var cacheKey = GetCacheKey(stats.PlayerId, stats.ShipId);
            var json = JsonSerializer.Serialize(stats);
            var expiry = TimeSpan.FromHours(CACHE_EXPIRY_HOURS);
            
            await _redisDb.StringSetAsync(cacheKey, json, expiry);
        }

        private static string GetCacheKey(Guid playerId, Guid shipId)
        {
            return $"player_stats:{playerId}:{shipId}";
        }

        #endregion
    }
} 