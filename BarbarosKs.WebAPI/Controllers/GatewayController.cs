// Controllers/GatewayController.cs

using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.WebAPI.World;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/gateway")] // API adresi
[Authorize]
public class GatewayController(ILogger<GatewayController> logger, GameWorld gameWorld, IPlayerService playerService)
    : ControllerBase
{
    // Mevcut GameWorld'ünüzü inject edin

    // Headless Unity Server bir oyuncu bağlandığında buraya istek atacak
    [HttpPost("connect")]
    public async Task<IActionResult> OnPlayerConnect([FromBody] ConnectionPayload payload)
    {
        logger.LogInformation("Connection request received for ShipId: {ShipId}", payload.shipId);

        // TODO: Gelen Auth Token ile oyuncuyu doğrulayın.
        // TODO: Oyuncunun gemisini veritabanından bulun.
        // var ship = ...
        var accountId = GetAccountIdFromToken();
        if (accountId == null) return Unauthorized();
        var ship2 = await playerService.GetShipDetailsAsync(accountId.Value, payload.shipId);

        await gameWorld.AddShipToWorldAsync(ship2);

        return Ok(new { status = "success", message = "Player ship added to world." });
    }

    // Headless Unity Server bir oyuncu saldırı yaptığında buraya istek atacak
    [HttpPost("attack")]
    public async Task<IActionResult> OnPlayerAttack([FromBody] C2S_PlayerActionData actionData)
    {
        // Saldırı mantığını işlemek için CombatManager'ı kullanın
        logger.LogInformation("Attack request received for TargetId: {TargetId}", actionData.TargetEntityId);

        // TODO: CombatManager'ı çağır ve sonucu işle
        // var combatResult = await _combatManager.ProcessPrimaryAttackAsync(...);

        // Unity'e hasar sonucunu dön
        return Ok(new { damage = 50, isCritical = false });
    }

    /// <summary>
    /// Token içindeki 'uid' claim'ini okuyarak kullanıcının hesap ID'sini döndürür.
    /// </summary>
    private Guid? GetAccountIdFromToken()
    {
        var accountIdClaim = User.FindFirst("uid")?.Value;
        return Guid.TryParse(accountIdClaim, out var accountId) ? accountId : null;
    }
}

// Bu DTO'yu API çağrıları için tanımlayın
public class ConnectionPayload
{
    public Guid shipId { get; set; }
    public string token { get; set; }
}