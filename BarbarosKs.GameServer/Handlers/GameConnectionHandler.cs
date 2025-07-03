using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Extensions;
using BarbarosKs.GameServer.Handlers.Actions;
using BarbarosKs.GameServer.Handlers.Messaging;
using BarbarosKs.GameServer.World;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace BarbarosKs.GameServer.Handlers
{
    /// <summary>
    /// TCP bağlantı yönetimi için refactored handler
    /// Mesaj routing MessageRouter'a delegate edilir
    /// Clean Architecture ile MMO Design Patterns kullanır
    /// </summary>
    public class GameConnectionHandler : IGameMessageHandler
    {
        private readonly ILogger<GameConnectionHandler> _logger;
        private readonly GameWorld _gameWorld;
        private readonly IConfiguration _configuration;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMessageBroadcaster _messageBroadcaster;
        private readonly ConcurrentDictionary<string, GameClient> _clients;

        private TcpListener? _tcpListener;
        private readonly int _port;
        private bool _isRunning;

        public GameConnectionHandler(
            ILogger<GameConnectionHandler> logger,
            GameWorld gameWorld,
            IConfiguration configuration,
            IServiceScopeFactory scopeFactory,
            IMessageBroadcaster messageBroadcaster,
            ConcurrentDictionary<string, GameClient> clients)
        {
            _logger = logger;
            _gameWorld = gameWorld;
            _configuration = configuration;
            _scopeFactory = scopeFactory;
            _messageBroadcaster = messageBroadcaster;
            _clients = clients; // DI container'dan gelen shared instance
            _port = configuration.GetValue("GameServer:Port", 9999);
            
            _logger.LogInformation("📋 [CONNECTION] GameConnectionHandler initialized with client dictionary reference: {HashCode}", clients.GetHashCode());
        }

        #region TCP Connection Management

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _tcpListener = new TcpListener(IPAddress.Any, _port);
            _tcpListener.Start();
            _isRunning = true;
            _logger.LogInformation("🚀 [CONNECTION] GameConnectionHandler started on port {Port}", _port);

            while (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var tcpClient = await _tcpListener.AcceptTcpClientAsync(cancellationToken);
                    var clientId = Guid.NewGuid().ToString();
                    var gameClient = new GameClient(clientId, tcpClient, this);

                    if (!_clients.TryAdd(clientId, gameClient)) continue;
                    
                    _logger.LogInformation("🔗 [CONNECTION] Client connected with ID: {ClientId}. Total clients: {ClientCount}. Dictionary HashCode: {HashCode}", 
                        clientId, _clients.Count, _clients.GetHashCode());
                    _ = Task.Run(() => HandleClientConnection(gameClient), cancellationToken);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) 
                { 
                    _logger.LogError(ex, "❌ [CONNECTION] Error accepting client connection."); 
                }
            }
        }

        public void Stop()
        {
            _logger.LogInformation("🛑 [CONNECTION] Stopping GameConnectionHandler...");
            _isRunning = false;
            _tcpListener?.Stop();
            
            foreach (var client in _clients.Values.ToList())
            {
                DisconnectClient(client.Id);
            }
            
            _logger.LogInformation("✅ [CONNECTION] GameConnectionHandler stopped");
        }

        private async Task HandleClientConnection(GameClient client)
        {
            try
            {
                await client.StartReceiving();
            }
            finally
            {
                DisconnectClient(client.Id);
            }
        }

        public void DisconnectClient(string clientId)
        {
            if (!_clients.TryRemove(clientId, out var client)) return;

            _logger.LogInformation("🔌 [CONNECTION] Disconnecting client: {ClientId}. Remaining clients: {ClientCount}", 
                clientId, _clients.Count);
            
            // Action timings'i temizle
            client.ClearActionTimings();
            client.Disconnect();

            if (!client.PlayerId.HasValue) return;
            
            // Oyuncunun gemilerini dünyadan kaldır
            var removedShipIds = _gameWorld.RemoveShipsByPlayer(client.PlayerId.Value);
            _logger.LogInformation("🌍 [CONNECTION] Player disconnected and removed from world: PlayerId={PlayerId}", client.PlayerId);

            // Diğer oyunculara despawn mesajları gönder
            foreach (var despawnMessage in removedShipIds.Select(shipId => new GameMessage 
            {
                Type = MessageType.S2C_EntityDespawn,
                DataJson = JsonConvert.SerializeObject(new S2C_EntityDespawnData 
                { 
                    EntityId = shipId.ToString(), 
                    Reason = "Disconnected" 
                })
            }))
            {
                _ = _messageBroadcaster.BroadcastMessageAsync(despawnMessage, clientId);
            }
        }

        #endregion

        #region Message Handling

        public async Task HandleClientMessage(string clientId, string message)
        {
            try
            {
                var gameMessage = JsonConvert.DeserializeObject<GameMessage>(message);
                if (gameMessage == null) 
                {
                    _logger.LogWarning("❌ [MESSAGE] Failed to deserialize message from client {ClientId}", clientId);
                    return;
                }
                
                if (!_clients.TryGetValue(clientId, out var client)) 
                {
                    _logger.LogWarning("❌ [MESSAGE] Client {ClientId} not found in clients dictionary", clientId);
                    return;
                }
                
                // Authentication kontrolü - JoinGame hariç tüm mesajlar için gerekli
                if (!client.IsAuthenticated && gameMessage.Type != MessageType.C2S_JoinGame)
                {
                    _logger.LogWarning("⚠️ [MESSAGE] Unauthenticated client {ClientId} tried to send {MessageType}. Disconnecting.", 
                        clientId, gameMessage.Type);
                    DisconnectClient(clientId);
                    return;
                }

                await ProcessGameMessageAsync(client, gameMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ [MESSAGE] Error processing message from client {ClientId}. Message: {Message}", 
                    clientId, message);
            }
        }

        private async Task ProcessGameMessageAsync(GameClient client, GameMessage message)
        {
            // JoinGame mesajlarını direkt handle et (authentication gerekli değil)
            if (message.Type == MessageType.C2S_JoinGame)
            {
                var success = await HandleJoinGameAsync(client, message);
                if (!success)
                {
                    DisconnectClient(client.Id);
                }
                return;
            }

            // Diğer tüm mesajları MessageRouter'a delegate et
            using var scope = _scopeFactory.CreateScope();
            var messageRouter = scope.ServiceProvider.GetRequiredService<MessageRouter>();
            await messageRouter.HandleClientMessage(client.Id, JsonConvert.SerializeObject(message));
        }

        /// <summary>
        /// JoinGame işlemini handle eder - Scoped servisleri kullanarak
        /// </summary>
        private async Task<bool> HandleJoinGameAsync(GameClient client, GameMessage message)
        {
            _logger.LogInformation("🟡 [JOIN] Join request received from client {ClientId}. Dictionary has {ClientCount} clients", 
                client.Id, _clients.Count);
            _logger.LogInformation("🔍 [JOIN] Message DataJson: {DataJson}", message.DataJson);

            using var scope = _scopeFactory.CreateScope();
            var joinGameHandler = scope.ServiceProvider.GetRequiredService<JoinGameActionHandler>();
            
            try
            {
                return await joinGameHandler.HandleJoinGameAsync(client, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ [JOIN] Error handling join game: ClientId={ClientId}", client.Id);
                return false;
            }
        }

        #endregion

        #region Client Access (Dependency Injection için)

        /// <summary>
        /// MessageRouter ve diğer handler'lar için client access
        /// </summary>
        public GameClient? GetClientById(string clientId)
        {
            return _clients.TryGetValue(clientId, out var client) ? client : null;
        }

        /// <summary>
        /// MessageBroadcaster için client dictionary access
        /// </summary>
        public ConcurrentDictionary<string, GameClient> GetClients()
        {
            return _clients;
        }

        #endregion

        #region Legacy Methods (Backward Compatibility)

        public async Task BroadcastMessageAsync(GameMessage message, string? excludeClientId = null)
        {
            await _messageBroadcaster.BroadcastMessageAsync(message, excludeClientId);
        }

        public async Task SendMessageToClientAsync(string clientId, GameMessage message)
        {
            await _messageBroadcaster.SendMessageToClientAsync(clientId, message);
        }

        #endregion
    }
}