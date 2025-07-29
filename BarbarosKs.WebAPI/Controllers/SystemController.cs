using BarbarosKs.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Diagnostics;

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

        public SystemController(ILogger<SystemController> logger, IConnectionMultiplexer redis)
        {
            _logger = logger;
            _redis = redis;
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

                return Ok(ApiResponse<RedisCacheStatsDto>.SuccessResult(stats, "Redis cache istatistikleri başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Redis cache istatistikleri alınırken hata oluştu");
                return StatusCode(500, ApiResponse<RedisCacheStatsDto>.ErrorResult("Redis cache istatistikleri alınamadı"));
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

                return Ok(ApiResponse<RedisPlayerSessionsDto>.SuccessResult(result, "Player sessions cache başarıyla alındı"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Player sessions cache alınırken hata oluştu");
                return StatusCode(500, ApiResponse<RedisPlayerSessionsDto>.ErrorResult("Player sessions cache alınamadı"));
            }
        }
    }

    #region DTOs

    public class RedisStatusDto
    {
        public bool IsConnected { get; set; }
        public int ConnectionCount { get; set; }
        public string[] EndPoints { get; set; } = Array.Empty<string>();
        public Dictionary<string, string> ServerInfo { get; set; } = new();
        public int DatabaseCount { get; set; }
        public DateTime LastPing { get; set; }
        public double PingTime { get; set; }
        public bool IsResponsive { get; set; }
    }

    public class SystemStatusDto
    {
        public DateTime Timestamp { get; set; }
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public long MemoryUsage { get; set; }
        public TimeSpan CpuTime { get; set; }
        public int ThreadCount { get; set; }
        public int HandleCount { get; set; }
        public bool IsRedisConnected { get; set; }
        public string Environment { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public string OsVersion { get; set; } = string.Empty;
        public int ProcessorCount { get; set; }
    }

    public class RedisCacheStatsDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalKeys { get; set; }
        public int ShipStatsCacheCount { get; set; }
        public int PlayerSessionCacheCount { get; set; }
    }

    public class RedisTestDto
    {
        public DateTime Timestamp { get; set; }
        public bool WriteTest { get; set; }
        public bool ReadTest { get; set; }
        public bool DeleteTest { get; set; }
        public bool IsConnected { get; set; }
        public TimeSpan PingTime { get; set; }
    }

    public class RedisKeysDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalKeys { get; set; }
        public List<RedisKeyInfo> Keys { get; set; } = new();
    }

    public class RedisKeyInfo
    {
        public string Key { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public double TTL { get; set; }
        public string Value { get; set; } = string.Empty;
        public int Size { get; set; }
    }

    public class RedisShipStatsDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalShipStats { get; set; }
        public List<ShipStatInfo> ShipStats { get; set; } = new();
    }

    public class ShipStatInfo
    {
        public string Key { get; set; } = string.Empty;
        public string ShipId { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public double TTL { get; set; }
        public int Size { get; set; }
    }

    public class RedisPlayerSessionsDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalPlayerSessions { get; set; }
        public List<PlayerSessionInfo> PlayerSessions { get; set; } = new();
    }

    public class PlayerSessionInfo
    {
        public string Key { get; set; } = string.Empty;
        public string PlayerId { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public double TTL { get; set; }
        public int Size { get; set; }
    }

    #endregion
} 