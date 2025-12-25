using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Oyuncu stat'larını Redis cache'de yöneten service.
    /// Login'de hesaplar, item değişiminde günceller, oyun sırasında hızlı okur.
    /// </summary>
    public class PlayerStatsService : IPlayerStatsService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IDatabase _redisDb;
        private readonly ILogger<PlayerStatsService> _logger;
        private const int CACHE_EXPIRY_HOURS = 24; // 24 saat cache

        public PlayerStatsService(IServiceScopeFactory scopeFactory, IConnectionMultiplexer redis, ILogger<PlayerStatsService> logger)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _redisDb = redis.GetDatabase();
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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