using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Handlers.Actions;
using BarbarosKs.GameServer.Handlers.Messaging;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using Newtonsoft.Json;
using System.Collections.Concurrent;

namespace BarbarosKs.GameServer.Handlers
{
    /// <summary>
    /// Message routing ve delegation için strategy pattern implementation
    /// Gelen mesajları uygun handler'lara yönlendirir
    /// </summary>
    public class MessageRouter(
        ILogger<MessageRouter> logger,
        IServiceProvider serviceProvider,
        IMessageBroadcaster messageBroadcaster,
        GameWorld gameWorld,
        ConcurrentDictionary<string, GameClient> clients)
        : IGameMessageHandler
    {
        public async Task HandleClientMessage(string clientId, string message)
        {
            try
            {
                var gameMessage = JsonConvert.DeserializeObject<GameMessage>(message);
                if (gameMessage == null) 
                {
                    logger.LogWarning("❌ [ROUTER] Failed to deserialize message from client {ClientId}", clientId);
                    return;
                }
                
                // Sadece önemli mesajları logla (Transform ve Ping hariç)
                if (gameMessage.Type != MessageType.C2S_TransformUpdate && gameMessage.Type != MessageType.C2S_Ping)
                {
                    logger.LogInformation("📨 [ROUTER] Message received: {MessageType} from client {ClientId}", gameMessage.Type, clientId);
                }

                await RouteMessage(clientId, gameMessage);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ [ROUTER] Error processing message from client {ClientId}. Message: {Message}", clientId, message);
            }
        }

        public void DisconnectClient(string clientId)
        {
            logger.LogInformation("🔌 [ROUTER] Disconnect request for client: {ClientId}", clientId);
            
            // Router'da disconnect işlemi direkt olarak gerçekleştirmiyor
            // Bu işlem GameConnectionHandler'da yapılıyor
            // Bu method sadece interface compliance için
        }

        private async Task RouteMessage(string clientId, GameMessage message)
        {
            switch (message.Type)
            {
                case MessageType.C2S_PlayerAction:
                    await HandlePlayerAction(clientId, message);
                    break;
                
                case MessageType.C2S_TransformUpdate:
                    await HandleTransformUpdate(clientId, message);
                    break;
                
                case MessageType.C2S_Ping:
                    await HandlePing(clientId, message);
                    break;
                    
                case MessageType.S2C_WorldState:
                case MessageType.S2C_EntitySpawn:
                case MessageType.S2C_EntityDespawn:
                case MessageType.S2C_TransformUpdate:
                case MessageType.S2C_HealthUpdate:
                case MessageType.S2C_ActionAcknowledged:
                case MessageType.S2C_ActionFailed:
                case MessageType.S2C_Pong:
                    // Server-to-Client mesajları burada işlenmez
                    logger.LogWarning("⚠️ [ROUTER] Client {ClientId} sent server message type: {MessageType}", clientId, message.Type);
                    break;
                
                default:
                    logger.LogWarning("❓ [ROUTER] Unknown message type received: {MessageType} from {ClientId}", message.Type, clientId);
                    break;
            }
        }

        private async Task HandlePlayerAction(string clientId, GameMessage message)
        {
            var actionData = JsonConvert.DeserializeObject<C2S_PlayerActionData>(message.DataJson);
            if (actionData == null)
            {
                logger.LogWarning("❌ [ROUTER] Failed to deserialize action data from client {ClientId}", clientId);
                return;
            }

            logger.LogInformation("🎯 [ROUTER] Routing action: {ActionType} from client {ClientId}", actionData.ActionType, clientId);

            // Action handler'ları ServiceProvider'dan al
            var actionHandlers = serviceProvider.GetServices<IActionHandler>();
            var handler = actionHandlers.FirstOrDefault(h => h.CanHandle(actionData.ActionType));
            
            if (handler == null)
            {
                logger.LogWarning("❌ [ROUTER] No handler found for action type: {ActionType}", actionData.ActionType);
                return;
            }

            // Client'ı session'dan al
            var client = GetClientById(clientId);
            if (client == null)
            {
                logger.LogWarning("❌ [ROUTER] Client {ClientId} not found in session", clientId);
                return;
            }

            await handler.HandleAsync(client, actionData);
        }

        private async Task HandleTransformUpdate(string clientId, GameMessage message)
        {
            var transformData = JsonConvert.DeserializeObject<C2S_TransformUpdateData>(message.DataJson);
            if (transformData == null) return;

            var client = GetClientById(clientId);
            if (client?.ActiveShipId == null) return;

            // Oyuncunun gemisinin pozisyonunu oyun dünyasında güncelle
            await gameWorld.UpdateShipTransformAsync(client.ActiveShipId.Value, transformData.Position, transformData.Rotation, transformData.Velocity);
            
            logger.LogDebug("🔄 [ROUTER] Transform update: ClientId={ClientId}, ShipId={ShipId}", clientId, client.ActiveShipId);
        }

        private async Task HandlePing(string clientId, GameMessage message)
        {
            var timestamp = JsonConvert.DeserializeObject<long>(message.DataJson);
            
            // Pong yanıtı gönder
            await messageBroadcaster.SendToClientAsync(clientId, MessageType.S2C_Pong, timestamp);
            
            logger.LogDebug("🏓 [ROUTER] Ping-Pong with client {ClientId}", clientId);
        }

        // Client'i clients dictionary'den al
        private GameClient? GetClientById(string clientId)
        {
            return clients.TryGetValue(clientId, out var client) ? client : null;
        }
    }
} 