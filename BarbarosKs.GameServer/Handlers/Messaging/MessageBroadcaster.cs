using System.Collections.Concurrent;
using BarbarosKs.GameServer.Core;
using BarbarosKs.Shared.DTOs;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer.Handlers.Messaging
{
    /// <summary>
    /// Message broadcasting operations implementation
    /// Client dictionary'sine dependency injection ile erişir
    /// </summary>
    public class MessageBroadcaster : IMessageBroadcaster
    {
        private readonly ILogger<MessageBroadcaster> _logger;
        private readonly ConcurrentDictionary<string, GameClient> _clients;

        public MessageBroadcaster(ILogger<MessageBroadcaster> logger, ConcurrentDictionary<string, GameClient> clients)
        {
            _logger = logger;
            _clients = clients;
            _logger.LogInformation("📋 [BROADCASTER] MessageBroadcaster initialized with client dictionary reference: {HashCode}", clients.GetHashCode());
        }

        public async Task BroadcastToAllAsync<T>(MessageType messageType, T data, string? excludeClientId = null)
        {
            var message = new GameMessage
            {
                Type = messageType,
                DataJson = JsonConvert.SerializeObject(data)
            };
            
            await BroadcastMessageAsync(message, excludeClientId);
        }

        public async Task SendToClientAsync<T>(string clientId, MessageType messageType, T data)
        {
            var message = new GameMessage
            {
                Type = messageType,
                DataJson = JsonConvert.SerializeObject(data)
            };
            
            await SendMessageToClientAsync(clientId, message);
        }

        public async Task BroadcastMessageAsync(GameMessage message, string? excludeClientId = null)
        {
            var json = JsonConvert.SerializeObject(message);
            var tasks = _clients.Values
                .Where(c => c.Id != excludeClientId && c.IsAuthenticated)
                .Select(c => c.SendMessage(json));
            
            try
            {
                await Task.WhenAll(tasks);
                _logger.LogDebug("📢 [BROADCAST] Message broadcasted: Type={MessageType}, Recipients={Count}", 
                    message.Type, tasks.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ [BROADCAST] Error broadcasting message: Type={MessageType}", message.Type);
            }
        }

        public async Task SendMessageToClientAsync(string clientId, GameMessage message)
        {
            _logger.LogInformation("📤 [SEND] Attempting to send message to client {ClientId}. MessageType: {MessageType}", clientId, message.Type);
            _logger.LogInformation("🔍 [SEND] Client dictionary status: Count={ClientCount}, HashCode={HashCode}", _clients.Count, _clients.GetHashCode());
            
            // Debug: tüm client ID'leri logla
            var allClientIds = _clients.Keys.ToList();
            _logger.LogInformation("👥 [SEND] All clients in dictionary: [{ClientIds}]", string.Join(", ", allClientIds));
            
            if (!_clients.TryGetValue(clientId, out var client))
            {
                _logger.LogWarning("❌ [SEND] Client {ClientId} not found in clients dictionary", clientId);
                _logger.LogWarning("🔍 [SEND] Dictionary contains {ClientCount} clients: {ClientIds}", 
                    _clients.Count, string.Join(", ", _clients.Keys));
                return;
            }

            _logger.LogInformation("✅ [SEND] Client found! IsAuthenticated: {IsAuthenticated}, PlayerId: {PlayerId}", 
                client.IsAuthenticated, client.PlayerId);

            try
            {
                var json = JsonConvert.SerializeObject(message);
                await client.SendMessage(json);
                _logger.LogInformation("✅ [SEND] Message sent successfully to client {ClientId}", clientId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ [SEND] Failed to send message to client {ClientId}", clientId);
            }
        }
    }
} 