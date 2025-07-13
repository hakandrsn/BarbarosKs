// Controllers/GatewayController.cs (Updated Version)
using BarbarosKs.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/gateway")]
[Authorize] // Bu endpoint'e sadece token ile erişilebilir.
public class GatewayController : ControllerBase
{
    private readonly ILogger<GatewayController> _logger;
    // private readonly CombatManager _combatManager; // TODO: Bir sonraki adımda bunu enjekte edeceğiz.

    // Sadece ihtiyacımız olan bağımlılıkları alıyoruz.
    public GatewayController(ILogger<GatewayController> logger /*, CombatManager combatManager*/)
    {
        _logger = logger;
        // _combatManager = combatManager;
    }

    /// <summary>
    /// Unity sunucusundan gelen bir saldırı isteğini işler.
    /// </summary>
    [HttpPost("attack")]
    public IActionResult OnPlayerAttack([FromBody] AttackRequestDto request)
    {
        _logger.LogInformation(
            "Attack request received from Attacker: {AttackerShipId} to Target: {TargetShipId}",
            request.AttackerShipId, request.TargetShipId);

        // TODO: Bu kısım, bir sonraki adımda gerçek CombatManager'ı çağıracak.
        // var combatResult = await _combatManager.ProcessPrimaryAttackAsync(request.AttackerShipId, request.TargetShipId);
        
        // --- MOCK CEVAP ÜRETME KISMI ---
        // Şimdilik testler için rastgele, dinamik bir cevap üretelim.
        var random = new Random();
        var damage = random.Next(30, 85); // 30 ile 85 arası rastgele hasar
        var isCritical = random.Next(0, 100) < 15; // %15 kritik vuruş şansı

        if (isCritical)
        {
            damage = (int)(damage * 1.5f); // Kritik vuruş hasarı %50 fazla olsun.
        }
        
        var response = new AttackResponseDto
        {
            Damage = damage,
            IsCritical = isCritical
        };
        // --- MOCK CEVAP SONU ---

        _logger.LogInformation("Attack processed. Damage: {Damage}, IsCritical: {IsCritical}", response.Damage, response.IsCritical);
        
        // Unity'e hasar sonucunu dön
        return Ok(response);
    }
    
    // Token'dan ID alma metodu burada kalabilir, gelecekte lazım olabilir.
    private Guid? GetAccountIdFromToken()
    {
        var accountIdClaim = User.FindFirst("uid")?.Value;
        return Guid.TryParse(accountIdClaim, out var accountId) ? accountId : null;
    }
}