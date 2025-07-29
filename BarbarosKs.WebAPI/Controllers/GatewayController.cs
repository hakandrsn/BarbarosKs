// Controllers/GatewayController.cs (Updated Version)

using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Managers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/gateway")]
// [Authorize] // Bu endpoint'e sadece token ile erişilebilir.
public class GatewayController(ILogger<GatewayController> logger, CombatManager combatManager) : ControllerBase
{
    /// <summary>
    /// Unity sunucusundan gelen bir saldırı isteğini işler.
    /// Normal gülle ile saldırıları yapar
    /// </summary>
    [HttpPost("attack")]
    public async Task<ActionResult<ApiResponse<AttackResponseDto>>> OnPlayerAttack([FromBody] AttackRequestDto request)
    {
        try
        {
            logger.LogInformation(
                "Attack request received from Attacker: {AttackerShipId} to Target: {TargetShipId}",
                request.AttackerShipId, request.TargetShipId);

            // Gerçek CombatManager'ı kullan
            var combatResult = await combatManager.ProcessPrimaryAttackAsync(request.AttackerShipId, request.TargetShipId);

            if (combatResult is { IsSuccess: true, DamageResult: not null })
            {
                var response = new AttackResponseDto
                {
                    Damage = (int)combatResult.DamageResult.FinalDamage,
                    IsCritical = combatResult.DamageResult.IsCritical
                };

                logger.LogInformation("Attack processed. Damage: {Damage}, IsCritical: {IsCritical}, Hit: {IsHit}", 
                    response.Damage, response.IsCritical, combatResult.DamageResult.IsHit);

                return Ok(ApiResponse<AttackResponseDto>.SuccessResult(
                    response, 
                    $"Saldırı başarılı. Hasar: {response.Damage}"
                ));
            }
            else
            {
                logger.LogWarning("Attack failed: {Message}", combatResult.Message);
                
                return BadRequest(ApiResponse<AttackResponseDto>.ErrorResult(
                    $"Saldırı başarısız: {combatResult.Message}"
                ));
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Attack processing error. Attacker: {AttackerShipId}, Target: {TargetShipId}", 
                request.AttackerShipId, request.TargetShipId);
            
            return StatusCode(500, ApiResponse<AttackResponseDto>.ErrorResult(
                "Sunucu tarafında bir hata oluştu."
            ));
        }
    }
}