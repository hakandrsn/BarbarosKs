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
public class GatewayController(
    ILogger<GatewayController> logger,
    CombatManager combatManager,
    AmmoManager ammoManager,
    IConnectionMultiplexer redis,
    GameDbContext context) : ControllerBase
{
    /// <summary>
    /// Unity sunucusundan gelen bir saldırı isteğini işler.
    /// Normal gülle ile saldırıları yapar
    /// ⚡ PERFORMANCE MONITORING: Her aşama ölçülür
    /// </summary>
    [HttpPost("attack")]
    public async Task<ActionResult<ApiResponse<AttackResponseDto>>> OnPlayerAttack([FromBody] AttackRequestDto request)
    {
        var totalStopwatch = Stopwatch.StartNew();
        var combatResult = await combatManager.ProcessPrimaryAttackAsync(request.AttackerShipId, request.TargetShipId);
        totalStopwatch.Stop();

        if (!combatResult.IsSuccess || combatResult.DamageResult == null)
        {
            return BadRequest(ApiResponse<AttackResponseDto>.ErrorResult($"Saldırı başarısız: {combatResult.Message ?? "Unknown"}"));
        }

        var response = new AttackResponseDto
        {
            Success = combatResult.IsSuccess,
            Damage = (int)combatResult.DamageResult.FinalDamage,
            IsCritical = combatResult.DamageResult.IsCritical,
            IsHit = combatResult.DamageResult.IsHit,
        };

        logger.LogInformation(
            "✅ ATTACK SUCCESS | Total: {TotalMs}ms | Damage: {Damage} | Critical: {IsCritical} | Hit: {IsHit}",
            totalStopwatch.ElapsedMilliseconds, response.Damage, response.IsCritical, response.IsHit);

        return Ok(ApiResponse<AttackResponseDto>.SuccessResult(response, "Saldırı başarılı."));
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

    /// <summary>
    /// Oyuncunun aktif güllesini değiştirir. (YENİ ENDPOINT)
    /// </summary>
    [HttpPost("change-cannonball")]
    public async Task<ActionResult<ApiResponse<object>>> OnChangeCannonball(
        [FromBody] ChangeCannonballRequestDto request)
    {
        var success = await ammoManager.ChangeCannonballTypeAsync(request.ShipId, request.NewCannonballCode);

        if (success)
        {
            return Ok(ApiResponse<object>.SuccessResult(new { newCannonballCode = request.NewCannonballCode },
                "Gülle başarıyla değiştirildi."));
        }
        else
        {
            return BadRequest(
                ApiResponse<object>.ErrorResult(
                    "Gülle değiştirilemedi. Gülle envanterde bulunmuyor veya bitmiş olabilir."));
        }
    }
}