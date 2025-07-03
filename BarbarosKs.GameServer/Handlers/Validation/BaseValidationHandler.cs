using BarbarosKs.GameServer.Core;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.GameServer.Handlers.Validation
{
    /// <summary>
    /// Chain of Responsibility için base validation handler
    /// </summary>
    public abstract class BaseValidationHandler : IValidationHandler
    {
        private IValidationHandler? _nextHandler;

        public virtual IValidationHandler SetNext(IValidationHandler handler)
        {
            _nextHandler = handler;
            return handler;
        }

        public virtual async Task<ValidationResult> ValidateAsync(GameClient client, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto? playerStats = null)
        {
            // Bu handler'da validation yap
            var result = await PerformValidation(client, actionData, playerStats);
            
            // Eğer başarısızsa veya sonraki handler yoksa sonucu döndür
            if (!result.IsValid || _nextHandler == null)
                return result;
            
            // Başarılıysa ve sonraki handler varsa zinciri devam ettir
            return await _nextHandler.ValidateAsync(client, actionData, playerStats);
        }

        /// <summary>
        /// Alt sınıflar bu metodu implement eder
        /// </summary>
        protected abstract Task<ValidationResult> PerformValidation(GameClient client, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto? playerStats = null);
    }
} 