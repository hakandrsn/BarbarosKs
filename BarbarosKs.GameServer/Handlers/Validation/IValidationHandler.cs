using BarbarosKs.GameServer.Core;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.GameServer.Handlers.Validation
{
    /// <summary>
    /// Chain of Responsibility Pattern için Validation Interface
    /// </summary>
    public interface IValidationHandler
    {
        /// <summary>
        /// Zincirde bir sonraki handler'ı set eder
        /// </summary>
        IValidationHandler SetNext(IValidationHandler handler);
        
        /// <summary>
        /// Validation'ı gerçekleştirir
        /// </summary>
        /// <param name="client">Validate edilecek client</param>
        /// <param name="actionData">Action data</param>
        /// <param name="playerStats">Player stats (eğer gerekiyorsa)</param>
        /// <returns>Validation result</returns>
        Task<ValidationResult> ValidateAsync(GameClient client, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto? playerStats = null);
    }

    /// <summary>
    /// Validation sonucu
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public ActionResultCode? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
        
        public static ValidationResult Success() => new() { IsValid = true };
        public static ValidationResult Fail(ActionResultCode errorCode, string errorMessage) => new() 
        { 
            IsValid = false, 
            ErrorCode = errorCode, 
            ErrorMessage = errorMessage 
        };
    }
} 