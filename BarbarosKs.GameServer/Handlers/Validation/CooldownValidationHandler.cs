using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Extensions;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.GameServer.Handlers.Validation
{
    /// <summary>
    /// Attack cooldown kontrolü yapan validation handler
    /// </summary>
    public class CooldownValidationHandler : BaseValidationHandler
    {
        private readonly ILogger<CooldownValidationHandler> _logger;

        public CooldownValidationHandler(ILogger<CooldownValidationHandler> logger)
        {
            _logger = logger;
        }

        protected override async Task<ValidationResult> PerformValidation(GameClient client, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto? playerStats = null)
        {
            if (playerStats == null)
            {
                _logger.LogWarning("❌ [COOLDOWN VALIDATION] Player stats null: PlayerId={PlayerId}", client.PlayerId);
                return ValidationResult.Fail(ActionResultCode.ServerError, "Player stats bulunamadı");
            }

            // Son attack zamanını kontrol et
            var lastAttackTime = client.GetLastActionTime("attack");
            var requiredCooldown = 60f / playerStats.AttackRate; // Saniye cinsinden cooldown

            if (lastAttackTime.HasValue)
            {
                var timeSinceLastAttack = (DateTime.UtcNow - lastAttackTime.Value).TotalSeconds;
                if (timeSinceLastAttack < requiredCooldown)
                {
                    var remainingCooldown = requiredCooldown - timeSinceLastAttack;
                    _logger.LogWarning("❌ [COOLDOWN VALIDATION] Attack on cooldown: PlayerId={PlayerId}, RemainingCooldown={RemainingCooldown}s", 
                        client.PlayerId, remainingCooldown);

                    return ValidationResult.Fail(ActionResultCode.Cooldown, $"Saldırı bekleme süresi: {remainingCooldown:F1}s");
                }
            }

            _logger.LogDebug("✅ [COOLDOWN VALIDATION] Cooldown check passed: PlayerId={PlayerId}", client.PlayerId);
            return ValidationResult.Success();
        }
    }
} 