using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.World;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs.Game;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer.Handlers
{
    /// <summary>
    /// TCP istemci bağlantılarını kabul eden, yöneten ve gelen mesajları işleyen ana ağ sınıfı.
    /// </summary>
    public class GameConnectionHandler(
        ILogger<GameConnectionHandler> logger,
        GameWorld gameWorld,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory)
        : IGameMessageHandler
    {
        // Scoped servisleri (DbContext, TokenService) kullanmak için

        private readonly ConcurrentDictionary<string, GameClient> _clients = new();
        private TcpListener? _tcpListener;
        private readonly int _port = configuration.GetValue("GameServer:Port", 9999);
        private bool _isRunning;

        #region Bağlantı Yönetimi

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _tcpListener = new TcpListener(IPAddress.Any, _port);
            _tcpListener.Start();
            _isRunning = true;
            logger.LogInformation("GameConnectionHandler started on port {Port}", _port);

            while (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var tcpClient = await _tcpListener.AcceptTcpClientAsync(cancellationToken);
                    var clientId = Guid.NewGuid().ToString(); // Geçici bağlantı ID'si
                    var gameClient = new GameClient(clientId, tcpClient, this);

                    if (!_clients.TryAdd(clientId, gameClient)) continue;
                    logger.LogInformation("Client connected with temporary ID: {ClientId}", clientId);
                    _ = Task.Run(() => HandleClientConnection(gameClient), cancellationToken);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { logger.LogError(ex, "Error accepting client connection."); }
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _tcpListener?.Stop();
            foreach (var client in _clients.Values.ToList())
            {
                DisconnectClient(client.Id);
            }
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

            client.Disconnect();

            if (!client.PlayerId.HasValue) return;
            var removedShipIds = gameWorld.RemoveShipsByPlayer(client.PlayerId.Value);
            logger.LogInformation("Player disconnected and removed from world: PlayerId={PlayerId}", client.PlayerId);

            foreach (var despawnMessage in removedShipIds.Select(shipId => new GameMessage {
                         Type = MessageType.S2C_EntityDespawn,
                         DataJson = JsonConvert.SerializeObject(new S2C_EntityDespawnData { EntityId = shipId.ToString(), Reason = "Disconnected" })
                     }))
            {
                _ = BroadcastMessageAsync(despawnMessage, clientId);
            }
        }

        #endregion

        #region Mesaj İşleme

        public async Task HandleClientMessage(string clientId, string message)
        {
            try
            {
                var gameMessage = JsonConvert.DeserializeObject<GameMessage>(message);
                if (gameMessage == null) return;
                
                if (!_clients.TryGetValue(clientId, out var client)) return;
                
                if (!client.IsAuthenticated && gameMessage.Type != MessageType.C2S_JoinGame)
                {
                    logger.LogWarning("Unauthenticated client {ClientId} tried to send {MessageType}. Disconnecting.", clientId, gameMessage.Type);
                    DisconnectClient(clientId);
                    return;
                }

                await ProcessGameMessageAsync(client, gameMessage);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deserializing message from client {ClientId}", clientId);
            }
        }

        private async Task ProcessGameMessageAsync(GameClient client, GameMessage message)
        {
            switch (message.Type)
            {
                case MessageType.C2S_JoinGame:
                    await HandleJoinGameAsync(client, message);
                    break;
                case MessageType.C2S_TransformUpdate:
                case MessageType.C2S_PlayerAction:
                case MessageType.C2S_Ping:
                case MessageType.S2C_WorldState:
                case MessageType.S2C_EntitySpawn:
                case MessageType.S2C_EntityDespawn:
                case MessageType.S2C_TransformUpdate:
                case MessageType.S2C_HealthUpdate:
                case MessageType.S2C_ActionAcknowledged:
                case MessageType.S2C_ActionFailed:
                case MessageType.S2C_Pong:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private async Task HandleJoinGameAsync(GameClient client, GameMessage message)
        {
            // Scoped servisleri (DbContext, TokenService) güvenli bir şekilde kullanmak için yeni bir scope oluşturuyoruz.
            using var scope = scopeFactory.CreateScope();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
            var dbContext = scope.ServiceProvider.GetRequiredService<GameDbContext>();

            var joinData = JsonConvert.DeserializeObject<C2S_JoinGameData>(message.DataJson);
            if (joinData == null) { DisconnectClient(client.Id); return; }

            // İstemciden gelen token'ı doğrula ve içinden Account ID'yi al.
            var accountId = tokenService.ValidateJwtToken(joinData.AuthToken);
            if (accountId == null)
            {
                logger.LogWarning("Invalid join token from client {ClientId}", client.Id);
                DisconnectClient(client.Id);
                return;
            }

            // Veritabanından oyuncuyu ve seçtiği gemiyi çek
            var player = await dbContext.Players.FirstOrDefaultAsync(p => p.AccountId == accountId.Value);
            var ship = await dbContext.Ships.Include(s => s.Player).FirstOrDefaultAsync(s => s.Id == joinData.SelectedShipId && player != null && s.PlayerId == player.Id);
            
            if (ship == null)
            {
                if (player != null)
                    logger.LogWarning("Player {PlayerId} tried to join with a ship they don't own: {ShipId}",
                        player.Id, joinData.SelectedShipId);
                DisconnectClient(client.Id);
                return;
            }

            // Her şey yolunda, istemciyi "doğrulanmış" olarak işaretle ve ID'lerini ata.
            client.IsAuthenticated = true;
            client.PlayerId = player?.Id;
            client.ActiveShipId = ship.Id;
            
            // Gemiyi oyun dünyasına ekle
            gameWorld.AddShipToWorld(ship);
            if (player != null)
            {
                logger.LogInformation(
                    "Player authenticated and ship added to world. PlayerId: {PlayerId}, ShipId: {ShipId}", player.Id,
                    ship.Id);

                // 1. Yeni bağlanan oyuncuya mevcut dünya durumunu gönder
                var worldStateData = gameWorld.GetWorldState(player.Id, ship.Id);
                var worldStateMessage = new GameMessage
                    { Type = MessageType.S2C_WorldState, DataJson = JsonConvert.SerializeObject(worldStateData) };
                await SendMessageToClientAsync(client.Id, worldStateMessage);

                // 2. Diğer oyunculara yeni geminin dünyaya katıldığını bildir
                var spawnData = new S2C_EntitySpawnData
                    { Entity = worldStateData.Entities.First(e => e.EntityId == ship.Id.ToString()) };
                var spawnMessage = new GameMessage
                    { Type = MessageType.S2C_EntitySpawn, DataJson = JsonConvert.SerializeObject(spawnData) };
                await BroadcastMessageAsync(spawnMessage, client.Id);
            }
        }

        #endregion

        #region Mesaj Yayınlama
        
        public async Task BroadcastMessageAsync(GameMessage message, string? excludeClientId = null)
        {
            var json = JsonConvert.SerializeObject(message);
            var tasks = _clients.Values
                .Where(c => c.Id != excludeClientId && c.IsAuthenticated)
                .Select(c => c.SendMessage(json));
            await Task.WhenAll(tasks);
        }

        public async Task SendMessageToClientAsync(string clientId, GameMessage message)
        {
            if (_clients.TryGetValue(clientId, out var client))
            {
                var json = JsonConvert.SerializeObject(message);
                await client.SendMessage(json);
            }
        }

        #endregion
    }
}