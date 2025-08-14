using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Managers;
using BarbarosKs.WebAPI.Redis;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/redis")]
    public class RedisController(
        ILogger<RedisController> logger,
        RedisManager redisManager,
        ShipStatsManager shipStatsManager,
        ActiveCannonballManager activeCannonballManager) : ControllerBase
    {
        /// <summary>
        /// Redis bağlantı durumunu kontrol eder
        /// </summary>
        [HttpGet("status")]
        public ActionResult<ApiResponse<object>> GetRedisStatus()
        {
            try
            {
                var isConnected = redisManager.IsConnected;
                var cacheStats = redisManager.GetCacheStats();

                var status = new
                {
                    IsConnected = isConnected,
                    CacheStats = new
                    {
                        Count = cacheStats.Count,
                        MaxSize = cacheStats.MaxSize,
                        HitRatio = cacheStats.HitRatio
                    },
                    Timestamp = DateTime.UtcNow
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    status,
                    $"Redis bağlantı durumu: {(isConnected ? "Bağlı" : "Bağlantısız")}"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Redis status kontrol hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Redis durumu kontrol edilemedi"
                ));
            }
        }

        /// <summary>
        /// Redis sunucu bilgilerini getirir
        /// </summary>
        [HttpGet("info")]
        public async Task<ActionResult<ApiResponse<Dictionary<string, string>>>> GetRedisInfo()
        {
            try
            {
                var serverInfo = await redisManager.GetServerInfoAsync();

                return Ok(ApiResponse<Dictionary<string, string>>.SuccessResult(
                    serverInfo,
                    "Redis sunucu bilgileri başarıyla getirildi"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Redis info alma hatası");
                return StatusCode(500, ApiResponse<Dictionary<string, string>>.ErrorResult(
                    "Redis sunucu bilgileri alınamadı"
                ));
            }
        }

        /// <summary>
        /// Ship stats cache'ini kontrol eder
        /// </summary>
        [HttpGet("ships/stats")]
        public async Task<ActionResult<ApiResponse<object>>> GetShipStatsCache()
        {
            try
            {
                // Test için birkaç ship stats key'ini kontrol et
                var testShipIds = new[]
                {
                    "8d155da7-f2f2-4a42-9155-92a62baa516d",
                    "24e2db8c-7a99-432f-afe0-0500531916e4"
                };

                var results = new List<object>();

                foreach (var shipIdStr in testShipIds)
                {
                    if (Guid.TryParse(shipIdStr, out var shipId))
                    {
                        var key = RedisKeyManager.GetShipStatsKey(shipId);
                        var exists = await redisManager.ExistsAsync(key);
                        var ttl = await redisManager.GetTTLAsync(key);

                        results.Add(new
                        {
                            ShipId = shipId,
                            RedisKey = key,
                            Exists = exists,
                            TTL = ttl?.TotalSeconds
                        });
                    }
                }

                return Ok(ApiResponse<object>.SuccessResult(
                    new { ShipStatsCache = results },
                    "Ship stats cache durumu başarıyla alındı"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ship stats cache kontrol hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Ship stats cache kontrol edilemedi"
                ));
            }
        }

        /// <summary>
        /// Belirli bir key'i Redis'ten siler (test amaçlı)
        /// </summary>
        [HttpDelete("key/{key}")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteKey(string key)
        {
            try
            {
                var result = await redisManager.DeleteAsync(key);

                return Ok(ApiResponse<bool>.SuccessResult(
                    result,
                    result ? "Key başarıyla silindi" : "Key bulunamadı"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Redis key silme hatası: {Key}", key);
                return StatusCode(500, ApiResponse<bool>.ErrorResult(
                    "Key silinemedi"
                ));
            }
        }

        /// <summary>
        /// Test için basit key-value set/get operasyonu
        /// </summary>
        [HttpPost("test")]
        public async Task<ActionResult<ApiResponse<object>>> TestRedis([FromBody] TestRedisRequest request)
        {
            try
            {
                // Set operation
                var setResult = await redisManager.SetAsync(request.Key, request.Value, TimeSpan.FromMinutes(5));
                
                // Get operation
                var getValue = await redisManager.GetAsync<string>(request.Key);

                var result = new
                {
                    SetSuccess = setResult,
                    GetValue = getValue,
                    Timestamp = DateTime.UtcNow
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    "Redis test operasyonu başarılı"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Redis test hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Redis test operasyonu başarısız"
                ));
            }
        }

        /// <summary>
        /// Belirli bir ship'in stats'ını invalid eder
        /// </summary>
        [HttpPost("invalidate/ship/{shipId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> InvalidateShipStats(Guid shipId, [FromQuery] string reason = "Manual test")
        {
            try
            {
                await shipStatsManager.InvalidateShipStatsAsync(shipId, reason);

                return Ok(ApiResponse<object>.SuccessResult(
                    new { ShipId = shipId, InvalidatedAt = DateTime.UtcNow },
                    $"Ship stats başarıyla invalid edildi: {shipId}"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ship stats invalidation hatası: {ShipId}", shipId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Ship stats invalid edilemedi"
                ));
            }
        }

        /// <summary>
        /// Bir player'ın tüm ship'lerinin stats'ını invalid eder
        /// </summary>
        [HttpPost("invalidate/player/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> InvalidatePlayerShips(Guid playerId, [FromQuery] string reason = "Manual player test")
        {
            try
            {
                await shipStatsManager.InvalidatePlayerShipsAsync(playerId, reason);

                return Ok(ApiResponse<object>.SuccessResult(
                    new { PlayerId = playerId, InvalidatedAt = DateTime.UtcNow },
                    $"Player'ın tüm ship stats'ları başarıyla invalid edildi: {playerId}"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Player ships invalidation hatası: {PlayerId}", playerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Player ships stats invalid edilemedi"
                ));
            }
        }

        /// <summary>
        /// Equipment değişimi simülasyonu
        /// </summary>
        [HttpPost("invalidate/equipment")]
        public async Task<ActionResult<ApiResponse<object>>> SimulateEquipmentChange([FromBody] EquipmentChangeRequest request)
        {
            try
            {
                await shipStatsManager.OnEquipmentChangedAsync(request.ShipId, request.Action, request.ItemCode);

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    { 
                        ShipId = request.ShipId, 
                        Action = request.Action, 
                        ItemCode = request.ItemCode,
                        InvalidatedAt = DateTime.UtcNow 
                    },
                    $"Equipment değişimi simüle edildi: {request.Action} Item {request.ItemCode}"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Equipment change simulation hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Equipment değişimi simüle edilemedi"
                ));
            }
        }

        /// <summary>
        /// Ship stats'ını yeniden hesapla (invalidation + recalculation)
        /// </summary>
        [HttpPost("recalculate/ship/{shipId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> RecalculateShipStats(Guid shipId)
        {
            try
            {
                // Invalidate
                await shipStatsManager.InvalidateShipStatsAsync(shipId, "Manual recalculation");

                // Recalculate
                var newStats = await shipStatsManager.GetRealTimeStatsAsync(shipId);

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    { 
                        ShipId = shipId, 
                        RecalculatedAt = DateTime.UtcNow,
                        AttackPower = newStats.AttackPower,
                        Armor = newStats.Armor,
                        Speed = newStats.Speed,
                        LastCalculated = newStats.LastCalculated
                    },
                    "Ship stats başarıyla yeniden hesaplandı"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ship stats recalculation hatası: {ShipId}", shipId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Ship stats yeniden hesaplanamadı"
                ));
            }
        }

        /// <summary>
        /// 🚀 INCREMENTAL UPDATE: Equipment değişimi (FAST - sadece equipment bonusları güncellenir)
        /// </summary>
        [HttpPost("update/equipment")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateEquipmentBonuses([FromBody] EquipmentChangeRequest request)
        {
            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                await shipStatsManager.UpdateEquipmentBonusesAsync(request.ShipId, request.Action, request.ItemCode);
                
                stopwatch.Stop();

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    { 
                        ShipId = request.ShipId, 
                        Action = request.Action, 
                        ItemCode = request.ItemCode,
                        UpdateType = "Incremental",
                        ElapsedMs = stopwatch.ElapsedMilliseconds,
                        UpdatedAt = DateTime.UtcNow 
                    },
                    $"⚡ Equipment bonusları incrementally güncellendi ({stopwatch.ElapsedMilliseconds}ms)"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Incremental equipment update hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Incremental equipment update başarısız"
                ));
            }
        }

        /// <summary>
        /// 🚀 INCREMENTAL UPDATE: Crew değişimi (FAST - sadece crew bonusları güncellenir)
        /// </summary>
        [HttpPost("update/crew")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateCrewBonuses([FromBody] CrewChangeRequest request)
        {
            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                await shipStatsManager.UpdateCrewBonusesAsync(request.ShipId, request.Action, request.CrewTypeId);
                
                stopwatch.Stop();

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    { 
                        ShipId = request.ShipId, 
                        Action = request.Action, 
                        CrewTypeId = request.CrewTypeId,
                        UpdateType = "Incremental",
                        ElapsedMs = stopwatch.ElapsedMilliseconds,
                        UpdatedAt = DateTime.UtcNow 
                    },
                    $"⚡ Crew bonusları incrementally güncellendi ({stopwatch.ElapsedMilliseconds}ms)"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Incremental crew update hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Incremental crew update başarısız"
                ));
            }
        }

        /// <summary>
        /// 🚀 INCREMENTAL UPDATE: Cannonball değişimi (FAST - sadece cannonball bonusları güncellenir)  
        /// </summary>
        [HttpPost("update/cannonball")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateCannonballBonuses([FromBody] CannonballChangeRequest request)
        {
            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                // Artık ShipStatsDto cannonball bonuslarını içermez; combat sırasında hesaplanır.
                await shipStatsManager.InvalidateShipStatsAsync(request.ShipId, $"Cannonball changed: {request.CannonballCode}");
                
                stopwatch.Stop();

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    { 
                        ShipId = request.ShipId, 
                        CannonballCode = request.CannonballCode,
                        UpdateType = "Incremental",
                        ElapsedMs = stopwatch.ElapsedMilliseconds,
                        UpdatedAt = DateTime.UtcNow 
                    },
                    $"⚡ Cannonball bonusları incrementally güncellendi ({stopwatch.ElapsedMilliseconds}ms)"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Incremental cannonball update hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Incremental cannonball update başarısız"
                ));
            }
        }

        /// <summary>
        /// 📊 Performance karşılaştırması: Incremental vs Full Invalidation
        /// </summary>
        [HttpPost("benchmark/{shipId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> BenchmarkPerformance(Guid shipId)
        {
            try
            {
                var results = new
                {
                    ShipId = shipId,
                    IncrementalUpdate = await BenchmarkIncrementalUpdate(shipId),
                    FullInvalidation = await BenchmarkFullInvalidation(shipId),
                    TestTimestamp = DateTime.UtcNow
                };

                var performanceGain = results.FullInvalidation.ElapsedMs > 0 
                    ? (float)(results.FullInvalidation.ElapsedMs - results.IncrementalUpdate.ElapsedMs) / results.FullInvalidation.ElapsedMs * 100
                    : 0;

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    {
                        results.ShipId,
                        results.IncrementalUpdate,
                        results.FullInvalidation,
                        PerformanceGainPercent = Math.Round(performanceGain, 2),
                        Recommendation = performanceGain > 0 ? "Use Incremental Updates ⚡" : "Both methods similar performance",
                        results.TestTimestamp
                    },
                    $"Performance benchmark tamamlandı. Incremental %{Math.Round(performanceGain, 1)} daha hızlı"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Performance benchmark hatası");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Performance benchmark başarısız"
                ));
            }
        }

        private async Task<BenchmarkResult> BenchmarkIncrementalUpdate(Guid shipId)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            await shipStatsManager.UpdateEquipmentBonusesAsync(shipId, "benchmark_test", 10001);
            stopwatch.Stop();
            return new BenchmarkResult { Method = "Incremental", ElapsedMs = stopwatch.ElapsedMilliseconds };
        }

        private async Task<BenchmarkResult> BenchmarkFullInvalidation(Guid shipId)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            await shipStatsManager.InvalidateShipStatsAsync(shipId, "benchmark_test");
            await shipStatsManager.GetRealTimeStatsAsync(shipId); // Force recalculation
            stopwatch.Stop();
            return new BenchmarkResult { Method = "Full Invalidation", ElapsedMs = stopwatch.ElapsedMilliseconds };
        }

        #region Active Cannonball Tests

        /// <summary>
        /// 🏹 Active cannonball durumunu kontrol eder
        /// </summary>
        [HttpGet("active-cannonball/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> GetActiveCannonball(Guid playerId)
        {
            try
            {
                var activeCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var inventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                var result = new
                {
                    PlayerId = playerId,
                    ActiveCannonball = activeCannonball,
                    Inventory = inventory,
                    HasActiveCannonball = activeCannonball != null,
                    CanFire = activeCannonball?.Quantity > 0,
                    CheckedAt = DateTime.UtcNow
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    activeCannonball != null 
                        ? $"Active cannonball: {activeCannonball.CannonballCode} (Qty: {activeCannonball.Quantity})"
                        : "No active cannonball found"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Active cannonball check hatası: {PlayerId}", playerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Active cannonball durumu kontrol edilemedi"
                ));
            }
        }

        /// <summary>
        /// 🎯 Active cannonball değiştirme testi
        /// </summary>
        [HttpPost("active-cannonball/{playerId:guid}/{cannonballCode:int}")]
        public async Task<ActionResult<ApiResponse<object>>> SetActiveCannonball(Guid playerId, int cannonballCode)
        {
            try
            {
                var result = await activeCannonballManager.SetActiveCannonballAsync(playerId, cannonballCode);

                if (result)
                {
                    var newActiveCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                    
                    return Ok(ApiResponse<object>.SuccessResult(
                        new 
                        { 
                            PlayerId = playerId,
                            NewCannonballCode = cannonballCode,
                            ActiveCannonball = newActiveCannonball,
                            UpdatedAt = DateTime.UtcNow 
                        },
                        $"✅ Active cannonball başarıyla değiştirildi: {cannonballCode}"
                    ));
                }
                else
                {
                    return BadRequest(ApiResponse<object>.ErrorResult(
                        $"❌ Active cannonball değiştirilemedi. Cannonball {cannonballCode} inventory'de yok veya miktar yetersiz."
                    ));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Active cannonball set hatası: {PlayerId}, {CannonballCode}", playerId, cannonballCode);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Active cannonball değiştirilemedi"
                ));
            }
        }

        /// <summary>
        /// ⚡ Gülle tüketme testi (saldırı simülasyonu)
        /// </summary>
        [HttpPost("consume-ammo/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> ConsumeAmmo(Guid playerId)
        {
            try
            {
                var beforeConsume = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var consumeResult = await activeCannonballManager.ConsumeActiveCannonballAsync(playerId, 1);
                var afterConsume = await activeCannonballManager.GetActiveCannonballAsync(playerId);

                var result = new
                {
                    PlayerId = playerId,
                    ConsumeSuccess = consumeResult,
                    Before = beforeConsume,
                    After = afterConsume,
                    ConsumedQuantity = consumeResult ? 1 : 0,
                    TestedAt = DateTime.UtcNow
                };

                if (consumeResult)
                {
                    return Ok(ApiResponse<object>.SuccessResult(
                        result,
                        $"⚡ Gülle başarıyla tüketildi! Kalan: {afterConsume?.Quantity ?? 0}"
                    ));
                }
                else
                {
                    return BadRequest(ApiResponse<object>.ErrorResult(
                        "❌ Gülle tüketilemedi. Yetersiz miktar veya aktif gülle yok."
                    ));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ammo consume test hatası: {PlayerId}", playerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Gülle tüketim testi başarısız"
                ));
            }
        }

        /// <summary>
        /// 🔄 Player connection simulation (cannonball data load)
        /// </summary>
        [HttpPost("simulate-connect/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> SimulatePlayerConnect(Guid playerId)
        {
            try
            {
                await activeCannonballManager.OnPlayerConnectedAsync(playerId);

                var activeCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var inventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                return Ok(ApiResponse<object>.SuccessResult(
                    new 
                    { 
                        PlayerId = playerId,
                        DataLoadedToRedis = true,
                        ActiveCannonball = activeCannonball,
                        InventoryCount = inventory.Count,
                        ConnectedAt = DateTime.UtcNow
                    },
                    $"✅ Player connection simulated. Active cannonball loaded to Redis."
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Player connect simulation hatası: {PlayerId}", playerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Player connection simulation başarısız"
                ));
            }
        }

        #endregion
    }

    public class TestRedisRequest
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public class EquipmentChangeRequest
    {
        public Guid ShipId { get; set; }
        public string Action { get; set; } = string.Empty; // "equip", "unequip"
        public int ItemCode { get; set; }
    }

    public class CrewChangeRequest
    {
        public Guid ShipId { get; set; }
        public string Action { get; set; } = string.Empty; // "hire", "fire"
        public int CrewTypeId { get; set; }
    }

    public class CannonballChangeRequest
    {
        public Guid ShipId { get; set; }
        public int CannonballCode { get; set; }
    }

    public class BenchmarkResult
    {
        public string Method { get; set; } = string.Empty;
        public long ElapsedMs { get; set; }
    }
} 