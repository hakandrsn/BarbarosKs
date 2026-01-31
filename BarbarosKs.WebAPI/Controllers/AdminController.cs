using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Managers;
using BarbarosKs.WebAPI.Redis;
using Microsoft.AspNetCore.Mvc;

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