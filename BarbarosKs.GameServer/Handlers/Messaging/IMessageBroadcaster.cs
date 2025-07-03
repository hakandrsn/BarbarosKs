using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.GameServer.Handlers.Messaging
{
    /// <summary>
    /// Message broadcasting işlemlerini handle eden interface
    /// </summary>
    public interface IMessageBroadcaster
    {
        /// <summary>
        /// Tüm bağlı client'lara mesaj gönderir
        /// </summary>
        Task BroadcastToAllAsync<T>(MessageType messageType, T data, string? excludeClientId = null);
        
        /// <summary>
        /// Belirli bir client'a mesaj gönderir
        /// </summary>
        Task SendToClientAsync<T>(string clientId, MessageType messageType, T data);
        
        /// <summary>
        /// Raw GameMessage olarak broadcast
        /// </summary>
        Task BroadcastMessageAsync(GameMessage message, string? excludeClientId = null);
        
        /// <summary>
        /// Raw GameMessage olarak tek client'a gönderim
        /// </summary>
        Task SendMessageToClientAsync(string clientId, GameMessage message);
    }
} 