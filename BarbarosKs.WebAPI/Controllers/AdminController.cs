using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Managers;
using BarbarosKs.WebAPI.Redis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin")]
    // [Authorize(Policy = "AdminOnly")] // Admin sadece
    public class AdminController(
        ILogger<AdminController> logger,
        ActiveCannonballManager activeCannonballManager,
        RedisManager redisManager,
        IServiceScopeFactory scopeFactory) : ControllerBase
    {
        #region Cannonball Management

        /// <summary>
        /// 🔥 FORCE: Tüm oyuncuların Redis gülle verilerini DB'ye sync eder
        /// </summary>
        [HttpPost("cannonball/sync-all-to-db")]
        public async Task<ActionResult<ApiResponse<object>>> ForceyncAllCannonballsToDb()
        {
            try
            {
                logger.LogWarning("🚨 ADMIN: Force sync all cannonballs to DB started");

                var syncedPlayers = new List<object>();
                var errors = new List<string>();

                // Redis'ten tüm active cannonball key'lerini al
                var activeKeys = await redisManager.GetKeysAsync("player:active:cannonball:*");
                var inventoryKeys = await redisManager.GetKeysAsync("player:cannonball:inventory:*");

                var uniquePlayerIds = new HashSet<Guid>();

                // Active cannonball key'lerinden player ID'leri çıkar
                foreach (var key in activeKeys)
                {
                    var parts = key.Split(':');
                    if (parts.Length >= 4 && Guid.TryParse(parts[3], out var playerId))
                    {
                        uniquePlayerIds.Add(playerId);
                    }
                }

                // Inventory key'lerinden de player ID'leri çıkar
                foreach (var key in inventoryKeys)
                {
                    var parts = key.Split(':');
                    if (parts.Length >= 4 && Guid.TryParse(parts[3], out var playerId))
                    {
                        uniquePlayerIds.Add(playerId);
                    }
                }

                // Her player için sync yap
                foreach (var playerId in uniquePlayerIds)
                {
                    try
                    {
                        var activeCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                        var inventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                        // Force sync to DB
                        await SyncPlayerCannonballsToDbAsync(playerId);

                        syncedPlayers.Add(new
                        {
                            PlayerId = playerId,
                            ActiveCannonball = activeCannonball?.CannonballCode,
                            InventoryItems = inventory.Count,
                            TotalQuantity = inventory.Sum(i => i.Quantity),
                            SyncedAt = DateTime.UtcNow
                        });

                        logger.LogInformation("✅ Player cannonballs synced: {PlayerId}", playerId);
                    }
                    catch (Exception ex)
                    {
                        var error = $"Failed to sync player {playerId}: {ex.Message}";
                        errors.Add(error);
                        logger.LogError(ex, "❌ Failed to sync player cannonballs: {PlayerId}", playerId);
                    }
                }

                var result = new
                {
                    TotalPlayersFound = uniquePlayerIds.Count,
                    SuccessfulSyncs = syncedPlayers.Count,
                    Errors = errors.Count,
                    SyncedPlayers = syncedPlayers,
                    ErrorDetails = errors,
                    SyncedAt = DateTime.UtcNow
                };

                logger.LogWarning("🚨 ADMIN: Force sync completed. Success: {Success}, Errors: {Errors}", 
                    syncedPlayers.Count, errors.Count);

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    $"✅ Force sync completed: {syncedPlayers.Count} players synced, {errors.Count} errors"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ ADMIN: Force sync all cannonballs failed");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Force sync operation failed"
                ));
            }
        }

        /// <summary>
        /// 🔄 Specific player'ın gülle verilerini DB'ye sync eder
        /// </summary>
        [HttpPost("cannonball/sync-player/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> SyncPlayerCannonballs(Guid playerId)
        {
            try
            {
                logger.LogInformation("🔄 ADMIN: Syncing player cannonballs: {PlayerId}", playerId);

                var beforeSync = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var inventoryBefore = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                await SyncPlayerCannonballsToDbAsync(playerId);

                var afterSync = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var inventoryAfter = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                var result = new
                {
                    PlayerId = playerId,
                    Before = new
                    {
                        ActiveCannonball = beforeSync,
                        InventoryCount = inventoryBefore.Count,
                        TotalQuantity = inventoryBefore.Sum(i => i.Quantity)
                    },
                    After = new
                    {
                        ActiveCannonball = afterSync,
                        InventoryCount = inventoryAfter.Count,
                        TotalQuantity = inventoryAfter.Sum(i => i.Quantity)
                    },
                    SyncedAt = DateTime.UtcNow
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    $"✅ Player {playerId} cannonballs synced successfully"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ ADMIN: Failed to sync player cannonballs: {PlayerId}", playerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    $"Failed to sync player {playerId}"
                ));
            }
        }

        /// <summary>
        /// 🗑️ Player'ın Redis cannonball cache'ini temizler ve DB'den reload eder
        /// </summary>
        [HttpPost("cannonball/clear-cache/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> ClearPlayerCannonballCache(Guid playerId)
        {
            try
            {
                logger.LogInformation("🗑️ ADMIN: Clearing player cannonball cache: {PlayerId}", playerId);

                await activeCannonballManager.ForceReloadInventoryAsync(playerId);

                var reloadedActive = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var reloadedInventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                var result = new
                {
                    PlayerId = playerId,
                    CacheClearedAt = DateTime.UtcNow,
                    ReloadedData = new
                    {
                        ActiveCannonball = reloadedActive,
                        InventoryCount = reloadedInventory.Count,
                        TotalQuantity = reloadedInventory.Sum(i => i.Quantity)
                    }
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    $"✅ Cache cleared and reloaded for player {playerId}"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ ADMIN: Failed to clear cache: {PlayerId}", playerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    $"Failed to clear cache for player {playerId}"
                ));
            }
        }

        /// <summary>
        /// 📊 Redis'teki tüm gülle verilerini analiz eder
        /// </summary>
        [HttpGet("cannonball/redis-analysis")]
        public async Task<ActionResult<ApiResponse<object>>> AnalyzeRedisCannonballData()
        {
            try
            {
                logger.LogInformation("📊 ADMIN: Analyzing Redis cannonball data");

                var activeKeys = await redisManager.GetKeysAsync("player:active:cannonball:*");
                var inventoryKeys = await redisManager.GetKeysAsync("player:cannonball:inventory:*");

                var activeDetails = new List<object>();
                var inventoryDetails = new List<object>();

                // Active cannonball analysis
                foreach (var key in activeKeys)
                {
                    try
                    {
                        var data = await redisManager.GetAsync<ActiveCannonballData>(key);
                        var ttl = await redisManager.GetTtlAsync(key);
                        
                        activeDetails.Add(new
                        {
                            RedisKey = key,
                            PlayerId = data?.PlayerId,
                            CannonballCode = data?.CannonballCode,
                            Quantity = data?.Quantity,
                            LastUpdated = data?.LastUpdated,
                            TTL = ttl?.TotalMinutes,
                            Size = await redisManager.GetMemoryUsageAsync(key)
                        });
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Failed to analyze active key: {Key}", key);
                    }
                }

                // Inventory analysis
                foreach (var key in inventoryKeys)
                {
                    try
                    {
                        var data = await redisManager.GetAsync<List<CannonballInventoryItem>>(key);
                        var ttl = await redisManager.GetTtlAsync(key);
                        
                        inventoryDetails.Add(new
                        {
                            RedisKey = key,
                            ItemCount = data?.Count ?? 0,
                            TotalQuantity = data?.Sum(i => i.Quantity) ?? 0,
                            TTL = ttl?.TotalMinutes,
                            Size = await redisManager.GetMemoryUsageAsync(key)
                        });
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Failed to analyze inventory key: {Key}", key);
                    }
                }

                var analysis = new
                {
                    Summary = new
                    {
                        TotalActivePlayers = activeKeys.Count,
                        TotalInventoryPlayers = inventoryKeys.Count,
                        UniquePlayerCount = activeKeys.Union(inventoryKeys).Count(),
                        AnalyzedAt = DateTime.UtcNow
                    },
                    ActiveCannonballs = activeDetails,
                    Inventories = inventoryDetails,
                    MemoryUsage = new
                    {
                        TotalActiveSize = activeDetails.Sum(a => (long?)((dynamic)a).Size ?? 0),
                        TotalInventorySize = inventoryDetails.Sum(i => (long?)((dynamic)i).Size ?? 0)
                    }
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    analysis,
                    $"📊 Redis analysis complete: {activeKeys.Count} active, {inventoryKeys.Count} inventories"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ ADMIN: Redis analysis failed");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Redis analysis failed"
                ));
            }
        }

        /// <summary>
        /// ⚡ Player'a admin tarafından gülle ekler
        /// </summary>
        [HttpPost("cannonball/add-to-player")]
        public async Task<ActionResult<ApiResponse<object>>> AddCannonballsToPlayer([FromBody] AdminCannonballRequest request)
        {
            try
            {
                logger.LogWarning("⚡ ADMIN: Adding cannonballs to player: {PlayerId}, Code: {CannonballCode}, Quantity: {Quantity}",
                    request.PlayerId, request.CannonballCode, request.Quantity);

                await activeCannonballManager.OnCannonballPurchasedAsync(request.PlayerId, request.CannonballCode, request.Quantity);

                var updatedActive = await activeCannonballManager.GetActiveCannonballAsync(request.PlayerId);
                var updatedInventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(request.PlayerId);

                var result = new
                {
                    PlayerId = request.PlayerId,
                    AddedCannonball = request.CannonballCode,
                    AddedQuantity = request.Quantity,
                    UpdatedActive = updatedActive,
                    TotalInventoryItems = updatedInventory.Count,
                    TotalQuantity = updatedInventory.Sum(i => i.Quantity),
                    AddedAt = DateTime.UtcNow
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    $"⚡ Added {request.Quantity}x cannonball {request.CannonballCode} to player {request.PlayerId}"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ ADMIN: Failed to add cannonballs: {PlayerId}", request.PlayerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Failed to add cannonballs"
                ));
            }
        }

        #endregion

        #region Emergency Operations

        /// <summary>
        /// 🆘 EMERGENCY: Tüm cannonball cache'lerini temizler
        /// </summary>
        [HttpPost("emergency/clear-all-cannonball-cache")]
        public async Task<ActionResult<ApiResponse<object>>> EmergencyClearAllCannonballCache()
        {
            try
            {
                logger.LogCritical("🆘 EMERGENCY: Clearing ALL cannonball cache");

                var activeKeys = await redisManager.GetKeysAsync("player:active:cannonball:*");
                var inventoryKeys = await redisManager.GetKeysAsync("player:cannonball:inventory:*");
                var allKeys = activeKeys.Union(inventoryKeys).ToArray();

                if (allKeys.Any())
                {
                    await redisManager.DeleteAsync(allKeys);
                }

                var result = new
                {
                    ClearedKeys = allKeys.Length,
                    ActiveKeysCleared = activeKeys.Count,
                    InventoryKeysCleared = inventoryKeys.Count,
                    ClearedAt = DateTime.UtcNow
                };

                logger.LogCritical("🆘 EMERGENCY: Cache cleared. Keys: {Count}", allKeys.Length);

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    $"🆘 Emergency cache clear: {allKeys.Length} keys deleted"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ EMERGENCY: Failed to clear cache");
                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Emergency cache clear failed"
                ));
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Player'ın cannonball verilerini manuel olarak DB'ye sync eder
        /// </summary>
        private async Task SyncPlayerCannonballsToDbAsync(Guid playerId)
        {
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

            var ship = await context.Ships
                .Include(s => s.Inventory)
                .FirstOrDefaultAsync(s => s.PlayerId == playerId);

            if (ship == null)
            {
                logger.LogWarning("Ship not found for player: {PlayerId}", playerId);
                return;
            }

            // Active cannonball sync
            var activeCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
            if (activeCannonball != null)
            {
                ship.SetActiveCannonball(activeCannonball.CannonballCode);
            }

            // Inventory sync
            var inventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);
            foreach (var item in inventory)
            {
                var dbItem = ship.Inventory
                    .FirstOrDefault(sc => sc.ItemCode == item.CannonballCode && sc.Location == ItemLocation.AmmoSlot);

                if (dbItem != null)
                {
                    dbItem.SetQuantity(item.Quantity);
                }
                else if (item.Quantity > 0)
                {
                    // Add new item if not exists
                    ship.Inventory.Add(new ShipItem
                    {
                        ShipId = ship.Id,
                        ItemCode = item.CannonballCode,
                        Quantity = item.Quantity,
                        Location = ItemLocation.AmmoSlot
                    });
                }
            }

            await context.SaveChangesAsync();
            logger.LogInformation("✅ Player cannonballs synced to DB: {PlayerId}", playerId);
        }

        #endregion
    }

    #region Request DTOs

    public class AdminCannonballRequest
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
    }

    #endregion
}