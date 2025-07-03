using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Extensions;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.GameServer.Handlers.Validation
{
    /// <summary>
    /// Gülle (ammunition) kontrolü yapan validation handler
    /// </summary>
    public class AmmoValidationHandler : BaseValidationHandler
    {
        private readonly ILogger<AmmoValidationHandler> _logger;

        public AmmoValidationHandler(ILogger<AmmoValidationHandler> logger)
        {
            _logger = logger;
        }

        protected override async Task<ValidationResult> PerformValidation(GameClient client, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto? playerStats = null)
        {
            if (playerStats == null)
            {
                _logger.LogWarning("❌ [AMMO VALIDATION] Player stats null: PlayerId={PlayerId}", client.PlayerId);
                return ValidationResult.Fail(ActionResultCode.ServerError, "Player stats bulunamadı");
            }

            // Gülle kontrolü
            if (!playerStats.HasCannonballs || playerStats.RemainingCannonballs <= 0)
            {
                _logger.LogWarning("❌ [AMMO VALIDATION] Insufficient ammo: PlayerId={PlayerId}, HasCannonballs={HasCannonballs}, Remaining={Remaining}", 
                    client.PlayerId, playerStats.HasCannonballs, playerStats.RemainingCannonballs);

                return ValidationResult.Fail(ActionResultCode.InsufficientAmmo, "Gülle bitti! Liman'dan daha fazla gülle satın alın.");
            }

            _logger.LogDebug("✅ [AMMO VALIDATION] Ammo check passed: PlayerId={PlayerId}, Remaining={Remaining}", 
                client.PlayerId, playerStats.RemainingCannonballs);

            return ValidationResult.Success();
        }
    }
} 