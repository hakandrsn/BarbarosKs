// Controllers/GatewayController.cs (Updated Version)

using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Managers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using StackExchange.Redis;
using Microsoft.EntityFrameworkCore;
using BarbarosKs.Infrastructure.Data;
using System.Text.Json;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/gateway")]
// [Authorize] // Bu endpoint'e sadece token ile erişilebilir.
public class GatewayController(ILogger<GatewayController> logger, CombatManager combatManager, IConnectionMultiplexer redis, GameDbContext context) : ControllerBase
{
    /// <summary>
    /// Unity sunucusundan gelen bir saldırı isteğini işler.
    /// Normal gülle ile saldırıları yapar
    /// ⚡ PERFORMANCE MONITORING: Her aşama ölçülür
    /// </summary>
    [HttpPost("attack")]
    public async Task<ActionResult<ApiResponse<AttackResponseDto>>> OnPlayerAttack([FromBody] AttackRequestDto request)
    {
        // 🎯 TOTAL REQUEST TIMING
        var totalStopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8]; // Short request ID
        
        logger.LogInformation(
            "🎯 ATTACK START [ID:{RequestId}] Attacker: {AttackerShipId} → Target: {TargetShipId}",
            requestId, request.AttackerShipId, request.TargetShipId);

        try
        {
            // ⚡ COMBAT PROCESSING TIMING
            var combatStopwatch = Stopwatch.StartNew();
            
            logger.LogInformation("⚔️ [ID:{RequestId}] Starting combat processing...", requestId);

            var combatResult = await combatManager.ProcessPrimaryAttackAsync(request.AttackerShipId, request.TargetShipId);

            combatStopwatch.Stop();
            logger.LogInformation(
                "⚔️ [ID:{RequestId}] Combat processing completed in {CombatMs}ms", 
                requestId, combatStopwatch.ElapsedMilliseconds);

            if (combatResult is { IsSuccess: true, DamageResult: not null })
            {
                var response = new AttackResponseDto
                {
                    Damage = (int)combatResult.DamageResult.FinalDamage,
                    IsCritical = combatResult.DamageResult.IsCritical
                };

                totalStopwatch.Stop();

                logger.LogInformation(
                    "✅ [ID:{RequestId}] ATTACK SUCCESS | Total: {TotalMs}ms | Combat: {CombatMs}ms | Damage: {Damage} | Critical: {IsCritical} | Hit: {IsHit}", 
                    requestId, 
                    totalStopwatch.ElapsedMilliseconds,
                    combatStopwatch.ElapsedMilliseconds,
                    response.Damage, 
                    response.IsCritical, 
                    combatResult.DamageResult.IsHit);

                // 🚀 PERFORMANCE ALERT - Slow response warning
                if (totalStopwatch.ElapsedMilliseconds > 100)
                {
                    logger.LogWarning(
                        "⚠️ [ID:{RequestId}] SLOW ATTACK RESPONSE: {TotalMs}ms (threshold: 100ms)", 
                        requestId, totalStopwatch.ElapsedMilliseconds);
                }
                else if (totalStopwatch.ElapsedMilliseconds <= 20)
                {
                    logger.LogInformation(
                        "🚀 [ID:{RequestId}] BLAZING FAST ATTACK: {TotalMs}ms (excellent!)", 
                        requestId, totalStopwatch.ElapsedMilliseconds);
                }

                return Ok(ApiResponse<AttackResponseDto>.SuccessResult(
                    response, 
                    $"Saldırı başarılı. Hasar: {response.Damage}"
                ));
            }
            else
            {
                totalStopwatch.Stop();
                
                logger.LogWarning(
                    "❌ [ID:{RequestId}] ATTACK FAILED in {TotalMs}ms | Reason: {Message}", 
                    requestId, totalStopwatch.ElapsedMilliseconds, combatResult.Message);
                
                return BadRequest(ApiResponse<AttackResponseDto>.ErrorResult(
                    $"Saldırı başarısız: {combatResult.Message}"
                ));
            }
        }
        catch (Exception ex)
        {
            totalStopwatch.Stop();
            
            logger.LogError(ex, 
                "💥 [ID:{RequestId}] ATTACK ERROR in {TotalMs}ms | Attacker: {AttackerShipId}, Target: {TargetShipId}", 
                requestId, totalStopwatch.ElapsedMilliseconds, request.AttackerShipId, request.TargetShipId);
            
            return StatusCode(500, ApiResponse<AttackResponseDto>.ErrorResult(
                "Sunucu tarafında bir hata oluştu."
            ));
        }
    }

    /// <summary>
    /// 🔧 Redis connection test endpoint
    /// </summary>
    [HttpGet("test-redis")]
    public async Task<ActionResult<ApiResponse<object>>> TestRedis()
    {
        try
        {
            var database = redis.GetDatabase();
            var testKey = "test:redis:connection";
            var testValue = $"Redis works! {DateTime.UtcNow}";
            
            // Test Redis write
            var writeStopwatch = Stopwatch.StartNew();
            await database.StringSetAsync(testKey, testValue, TimeSpan.FromMinutes(1));
            writeStopwatch.Stop();
            
            // Test Redis read
            var readStopwatch = Stopwatch.StartNew();
            var readValue = await database.StringGetAsync(testKey);
            readStopwatch.Stop();
            
            logger.LogInformation("🚀 Redis Test: Write {WriteMs}ms + Read {ReadMs}ms = {TotalMs}ms", 
                writeStopwatch.ElapsedMilliseconds, readStopwatch.ElapsedMilliseconds,
                writeStopwatch.ElapsedMilliseconds + readStopwatch.ElapsedMilliseconds);
            
            return Ok(ApiResponse<object>.SuccessResult(new
            {
                IsConnected = readValue.HasValue,
                WriteTimeMs = writeStopwatch.ElapsedMilliseconds,
                ReadTimeMs = readStopwatch.ElapsedMilliseconds,
                Value = readValue.ToString()
            }, "Redis connection test successful"));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ Redis connection failed");
            return StatusCode(500, ApiResponse<object>.ErrorResult("Redis connection failed"));
        }
    }

    /// <summary>
    /// 🔧 Manuel ship cache endpoint
    /// </summary>
    [HttpPost("cache-ships")]
    public async Task<ActionResult<ApiResponse<object>>> CacheShips()
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var database = redis.GetDatabase();
            
            // Get all ships from DB
            var ships = await context.Ships
                .Include(s => s.Player)
                .ToListAsync();
            
            var cachedCount = 0;
            foreach (var ship in ships)
            {
                var shipKey = $"ship:data:{ship.Id}";
                var shipData = new
                {
                    ShipId = ship.Id,
                    PlayerId = ship.PlayerId,
                    Position = new { X = ship.PositionX, Y = ship.PositionY, Z = ship.PositionZ },
                    Rotation = new { X = ship.RotationX, Y = ship.RotationY, Z = ship.RotationZ, W = ship.RotationW },
                    CurrentHull = ship.CurrentHull,
                    MaxHull = ship.MaxHull,
                    CurrentVigor = ship.CurrentVigor,
                    MaxVigor = ship.MaxVigor,
                    Level = ship.Level,
                    Experience = ship.Experience,
                    Gold = ship.Gold,
                    Silver = ship.Silver,
                    ShipType = ship.Type,
                    IsInCombat = ship.IsInCombat,
                    IsDocked = ship.IsDocked,
                    IsSinking = ship.CurrentHull <= 0,
                    LastActivity = DateTime.UtcNow
                };
                
                var shipJson = JsonSerializer.Serialize(shipData);
                await database.StringSetAsync(shipKey, shipJson, TimeSpan.FromMinutes(30));
                cachedCount++;
            }
            
            stopwatch.Stop();
            
            logger.LogInformation("💾 Cached {Count} ships to Redis in {ElapsedMs}ms", 
                cachedCount, stopwatch.ElapsedMilliseconds);
            
            return Ok(ApiResponse<object>.SuccessResult(new
            {
                CachedShips = cachedCount,
                ElapsedMs = stopwatch.ElapsedMilliseconds
            }, $"{cachedCount} ships cached to Redis"));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ Failed to cache ships");
            return StatusCode(500, ApiResponse<object>.ErrorResult("Failed to cache ships"));
        }
    }
}