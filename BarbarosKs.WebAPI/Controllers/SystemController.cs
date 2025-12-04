using BarbarosKs.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace BarbarosKs.WebAPI.Controllers
{
    /// <summary>
    /// Sistem durumu ve monitoring için controller
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class SystemController : ControllerBase
    {
        private readonly ILogger<SystemController> _logger;
        private readonly IConnectionMultiplexer _redis;
        private readonly BarbarosKs.Infrastructure.Data.GameDbContext _context;

        public SystemController(ILogger<SystemController> logger, IConnectionMultiplexer redis, BarbarosKs.Infrastructure.Data.GameDbContext context)
        {
            _logger = logger;
            _redis = redis;
            _context = context;
        }

        /// <summary>
        /// Redis durumunu kontrol eder
        /// </summary>
        [HttpGet("redis/status")]
        public async Task<ActionResult<ApiResponse<RedisStatusDto>>> GetRedisStatus()
        {
            try
            {
                var status = new RedisStatusDto
                {
                    IsConnected = _redis.IsConnected,
                    ConnectionCount = _redis.GetEndPoints().Length, // TotalConnections yerine endpoint sayısı
                    EndPoints = _redis.GetEndPoints().Select(ep => ep.ToString()).ToArray(),
                    ServerInfo = new Dictionary<string, string>(),
                    DatabaseCount = 16, // Redis default genelde 16
                    LastPing = DateTime.UtcNow
                };

                // Redis server bilgilerini al
                foreach (var endpoint in _redis.GetEndPoints())
                {
                    var server = _redis.GetServer(endpoint);
                    if (server.IsConnected)
                    {
                        try
                        {
                            var infoArr = await server.InfoAsync();
                            var infoStr = string.Join("\n", infoArr.SelectMany(group =>
                                group.Select(kv => $"{group.Key}:{kv.Key}={kv.Value}")));
                            status.ServerInfo[endpoint.ToString()] = infoStr;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Redis server info alınamadı: {Endpoint}", endpoint);
                            status.ServerInfo[endpoint.ToString()] = "Error: " + ex.Message;
                        }
                    }
                }

                // Ping testi
                try
                {
                    var ping = await _redis.GetDatabase().PingAsync();
                    status.PingTime = ping.TotalMilliseconds;
                    status.IsResponsive = true;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis ping hatası");
                    status.PingTime = -1;
                    status.IsResponsive = false;
                }

                return Ok(ApiResponse<RedisStatusDto>.SuccessResult(status, "Redis durumu başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis durumu alınırken hata oluştu");
                return StatusCode(500, ApiResponse<RedisStatusDto>.ErrorResult("Redis durumu alınamadı"));
            }
        }

        /// <summary>
        /// Sistem durumunu kontrol eder
        /// </summary>
        [HttpGet("status")]
        public ActionResult<ApiResponse<SystemStatusDto>> GetSystemStatus()
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var status = new SystemStatusDto
                {
                    Timestamp = DateTime.UtcNow,
                    ProcessId = process.Id,
                    ProcessName = process.ProcessName,
                    MemoryUsage = process.WorkingSet64,
                    CpuTime = process.TotalProcessorTime,
                    ThreadCount = process.Threads.Count,
                    HandleCount = process.HandleCount,
                    IsRedisConnected = _redis.IsConnected,
                    Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
                    MachineName = Environment.MachineName,
                    OsVersion = Environment.OSVersion.ToString(),
                    ProcessorCount = Environment.ProcessorCount
                };

                return Ok(ApiResponse<SystemStatusDto>.SuccessResult(status, "Sistem durumu başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Sistem durumu alınırken hata oluştu");
                return StatusCode(500, ApiResponse<SystemStatusDto>.ErrorResult("Sistem durumu alınamadı"));
            }
        }

        /// <summary>
        /// Redis cache istatistiklerini alır
        /// </summary>
        [HttpGet("redis/cache-stats")]
        public async Task<ActionResult<ApiResponse<RedisCacheStatsDto>>> GetRedisCacheStats()
        {
            try
            {
                var database = _redis.GetDatabase();
                var stats = new RedisCacheStatsDto
                {
                    Timestamp = DateTime.UtcNow,
                    IsConnected = _redis.IsConnected
                };

                // Cache key'lerini say
                try
                {
                    var keysResult = await database.ExecuteAsync("KEYS", "*");
                    var keys = ((RedisResult[])keysResult).Select(x => (string)x).ToArray();
                    stats.TotalKeys = keys.Length;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis keys sayılamadı");
                    stats.TotalKeys = -1;
                }

                // Ship stats cache sayısı
                try
                {
                    var shipStatsKeysResult = await database.ExecuteAsync("KEYS", "ship:stats:*");
                    var shipStatsKeys = ((RedisResult[])shipStatsKeysResult).Select(x => (string)x).ToArray();
                    stats.ShipStatsCacheCount = shipStatsKeys.Length;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Ship stats cache sayılamadı");
                    stats.ShipStatsCacheCount = -1;
                }

                // Player session cache sayısı
                try
                {
                    var playerSessionKeysResult = await database.ExecuteAsync("KEYS", "player:session:*");
                    var playerSessionKeys = ((RedisResult[])playerSessionKeysResult).Select(x => (string)x).ToArray();
                    stats.PlayerSessionCacheCount = playerSessionKeys.Length;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Player session cache sayılamadı");
                    stats.PlayerSessionCacheCount = -1;
                }

                return Ok(ApiResponse<RedisCacheStatsDto>.SuccessResult(stats,
                    "Redis cache istatistikleri başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis cache istatistikleri alınırken hata oluştu");
                return StatusCode(500,
                    ApiResponse<RedisCacheStatsDto>.ErrorResult("Redis cache istatistikleri alınamadı"));
            }
        }

        /// <summary>
        /// Redis'i test eder
        /// </summary>
        [HttpPost("redis/test")]
        public async Task<ActionResult<ApiResponse<RedisTestDto>>> TestRedis()
        {
            try
            {
                var database = _redis.GetDatabase();
                var testKey = $"test:ping:{DateTime.UtcNow:yyyyMMddHHmmss}";
                var testValue = $"test_value_{Guid.NewGuid()}";

                // Write test
                var writeSuccess = await database.StringSetAsync(testKey, testValue, TimeSpan.FromMinutes(1));

                // Read test
                var readValue = await database.StringGetAsync(testKey);
                var readSuccess = readValue == testValue;

                // Delete test
                var deleteSuccess = await database.KeyDeleteAsync(testKey);

                var result = new RedisTestDto
                {
                    Timestamp = DateTime.UtcNow,
                    WriteTest = writeSuccess,
                    ReadTest = readSuccess,
                    DeleteTest = deleteSuccess,
                    IsConnected = _redis.IsConnected,
                    PingTime = await database.PingAsync()
                };

                return Ok(ApiResponse<RedisTestDto>.SuccessResult(result, "Redis test başarıyla tamamlandı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis test sırasında hata oluştu");
                return StatusCode(500, ApiResponse<RedisTestDto>.ErrorResult("Redis test başarısız"));
            }
        }

        /// <summary>
        /// Redis'teki tüm key'leri listeler
        /// </summary>
        [HttpGet("redis/keys")]
        public async Task<ActionResult<ApiResponse<RedisKeysDto>>> GetRedisKeys()
        {
            try
            {
                var database = _redis.GetDatabase();
                var result = new RedisKeysDto
                {
                    Timestamp = DateTime.UtcNow,
                    IsConnected = _redis.IsConnected,
                    Keys = new List<RedisKeyInfo>()
                };

                // Tüm key'leri al
                try
                {
                    var keysResult = await database.ExecuteAsync("KEYS", "*");
                    var keys = ((RedisResult[])keysResult).Select(x => (string)x).ToArray();
                    result.TotalKeys = keys.Length;

                    // Her key için detay bilgi al
                    foreach (var key in keys.Take(100)) // İlk 100 key'i al
                    {
                        try
                        {
                            var keyType = await database.KeyTypeAsync(key);
                            var ttl = await database.KeyTimeToLiveAsync(key);
                            var value = await database.StringGetAsync(key);

                            result.Keys.Add(new RedisKeyInfo
                            {
                                Key = key,
                                Type = keyType.ToString(),
                                TTL = ttl?.TotalSeconds ?? -1,
                                Value = value.HasValue ? value.ToString() : "null",
                                Size = value.HasValue ? value.ToString().Length : 0
                            });
                        }
                        catch (Exception ex)
                        {
                            result.Keys.Add(new RedisKeyInfo
                            {
                                Key = key,
                                Type = "error",
                                TTL = -1,
                                Value = $"Error: {ex.Message}",
                                Size = 0
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis keys alınamadı");
                    result.TotalKeys = -1;
                }

                return Ok(ApiResponse<RedisKeysDto>.SuccessResult(result, "Redis key'leri başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis key'leri alınırken hata oluştu");
                return StatusCode(500, ApiResponse<RedisKeysDto>.ErrorResult("Redis key'leri alınamadı"));
            }
        }

        /// <summary>
        /// Ship stats cache'lerini listeler
        /// </summary>
        [HttpGet("redis/ship-stats")]
        public async Task<ActionResult<ApiResponse<RedisShipStatsDto>>> GetRedisShipStats()
        {
            try
            {
                var database = _redis.GetDatabase();
                var result = new RedisShipStatsDto
                {
                    Timestamp = DateTime.UtcNow,
                    IsConnected = _redis.IsConnected,
                    ShipStats = new List<ShipStatInfo>()
                };

                try
                {
                    var keysResult = await database.ExecuteAsync("KEYS", "ship:stats:*");
                    var keys = ((RedisResult[])keysResult).Select(x => (string)x).ToArray();
                    result.TotalShipStats = keys.Length;

                    foreach (var key in keys)
                    {
                        try
                        {
                            var value = await database.StringGetAsync(key);
                            var ttl = await database.KeyTimeToLiveAsync(key);

                            result.ShipStats.Add(new ShipStatInfo
                            {
                                Key = key,
                                ShipId = key.Replace("ship:stats:", ""),
                                Value = value.HasValue ? value.ToString() : "null",
                                TTL = ttl?.TotalSeconds ?? -1,
                                Size = value.HasValue ? value.ToString().Length : 0
                            });
                        }
                        catch (Exception ex)
                        {
                            result.ShipStats.Add(new ShipStatInfo
                            {
                                Key = key,
                                ShipId = key.Replace("ship:stats:", ""),
                                Value = $"Error: {ex.Message}",
                                TTL = -1,
                                Size = 0
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Ship stats cache alınamadı");
                    result.TotalShipStats = -1;
                }

                return Ok(ApiResponse<RedisShipStatsDto>.SuccessResult(result, "Ship stats cache başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ship stats cache alınırken hata oluştu");
                return StatusCode(500, ApiResponse<RedisShipStatsDto>.ErrorResult("Ship stats cache alınamadı"));
            }
        }

        /// <summary>
        /// Player session cache'lerini listeler
        /// </summary>
        [HttpGet("redis/player-sessions")]
        public async Task<ActionResult<ApiResponse<RedisPlayerSessionsDto>>> GetRedisPlayerSessions()
        {
            try
            {
                var database = _redis.GetDatabase();
                var result = new RedisPlayerSessionsDto
                {
                    Timestamp = DateTime.UtcNow,
                    IsConnected = _redis.IsConnected,
                    PlayerSessions = new List<PlayerSessionInfo>()
                };

                try
                {
                    var keysResult = await database.ExecuteAsync("KEYS", "player:session:*");
                    var keys = ((RedisResult[])keysResult).Select(x => (string)x).ToArray();
                    result.TotalPlayerSessions = keys.Length;

                    foreach (var key in keys)
                    {
                        try
                        {
                            var value = await database.StringGetAsync(key);
                            var ttl = await database.KeyTimeToLiveAsync(key);

                            result.PlayerSessions.Add(new PlayerSessionInfo
                            {
                                Key = key,
                                PlayerId = key.Replace("player:session:", ""),
                                Value = value.HasValue ? value.ToString() : "null",
                                TTL = ttl?.TotalSeconds ?? -1,
                                Size = value.HasValue ? value.ToString().Length : 0
                            });
                        }
                        catch (Exception ex)
                        {
                            result.PlayerSessions.Add(new PlayerSessionInfo
                            {
                                Key = key,
                                PlayerId = key.Replace("player:session:", ""),
                                Value = $"Error: {ex.Message}",
                                TTL = -1,
                                Size = 0
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Player sessions cache alınamadı");
                    result.TotalPlayerSessions = -1;
                }

                return Ok(ApiResponse<RedisPlayerSessionsDto>.SuccessResult(result,
                    "Player sessions cache başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Player sessions cache alınırken hata oluştu");
                return StatusCode(500,
                    ApiResponse<RedisPlayerSessionsDto>.ErrorResult("Player sessions cache alınamadı"));
            }
        }

        [HttpPost("cleanup-inventory")]
        public async Task<ActionResult<ApiResponse<object>>> CleanupInventory()
        {
            try
            {
                var duplicates = await _context.ShipItems
                    .GroupBy(x => new { x.ShipId, x.Location, x.SlotIndex })
                    .Where(g => g.Count() > 1)
                    .Select(g => new { Key = g.Key, Items = g.ToList() })
                    .ToListAsync();

                int deletedCount = 0;
                foreach (var group in duplicates)
                {
                    // Keep the one with the highest quantity, or the first one created (if we had creation date, but we don't, so just pick one)
                    var keep = group.Items.OrderByDescending(x => x.Quantity).First();
                    var remove = group.Items.Where(x => x.Id != keep.Id).ToList();

                    _context.ShipItems.RemoveRange(remove);
                    deletedCount += remove.Count;
                }

                await _context.SaveChangesAsync();
                return Ok(ApiResponse<object>.SuccessResult(new { DeletedCount = deletedCount }, $"Cleaned up {deletedCount} duplicate items."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up inventory");
                return StatusCode(500, ApiResponse<object>.ErrorResult("Error cleaning up inventory"));
            }
        }
    }
}