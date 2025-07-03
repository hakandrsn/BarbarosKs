using BarbarosKs.GameServer.Core;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.GameServer.Handlers.Actions
{
    /// <summary>
    /// Action Handler Strategy Pattern Interface
    /// Her action type için ayrı handler implement edilir
    /// </summary>
    public interface IActionHandler
    {
        /// <summary>
        /// Bu handler'ın hangi action type'ları handle edebileceğini belirtir
        /// </summary>
        bool CanHandle(string actionType);
        
        /// <summary>
        /// Action'ı process eder
        /// </summary>
        /// <param name="client">Action'ı gönderen client</param>
        /// <param name="actionData">Action data</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>İşlemin başarılı olup olmadığını döner</returns>
        Task<bool> HandleAsync(GameClient client, C2S_PlayerActionData actionData, CancellationToken cancellationToken = default);
    }
} 