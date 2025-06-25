using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using BarbarosKs.GameServer.Models;
using BarbarosKs.GameServer.World;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer.Core;

public class GameServerCore : BackgroundService, IGameMessageHandler
{
    private readonly ILogger<GameServerCore> _logger;
    private readonly ConcurrentDictionary<string, GameClient> _clients;
    private readonly GameWorld _gameWorld;
    private TcpListener? _tcpListener;
    private const int Port = 9999;
    private readonly Timer _gameUpdateTimer;

    public GameServerCore(ILogger<GameServerCore> logger, GameWorld gameWorld)
    {
        _logger = logger;
        _clients = new ConcurrentDictionary<string, GameClient>();
        _gameWorld = gameWorld;
        _gameUpdateTimer = new Timer(GameUpdate, null, Timeout.Infinite, Timeout.Infinite);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _tcpListener = new TcpListener(IPAddress.Any, Port);
        _tcpListener.Start();
        _logger.LogInformation("Game server started on port {İ}", Port);

        // Oyun döngüsü başlat (60 FPS)
        _gameUpdateTimer.Change(0, 16);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var tcpClient = await _tcpListener.AcceptTcpClientAsync();
                var clientId = Guid.NewGuid().ToString();
                var gameClient = new GameClient(clientId, tcpClient, this);

                if (_clients.TryAdd(clientId, gameClient))
                {
                    _logger.LogInformation($"Client connected: {clientId}");
                    _ = Task.Run(() => HandleClient(gameClient), stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error accepting client connection");
            }
        }
    }

    private async Task HandleClient(GameClient client)
    {
        try
        {
            await client.StartReceiving();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error handling client {client.Id}");
        }
        finally
        {
            DisconnectClient(client.Id);
        }
    }

    public void DisconnectClient(string clientId)
    {
        if (_clients.TryRemove(clientId, out var client))
        {
            client.Disconnect();
            _gameWorld.RemovePlayer(clientId);
            _logger.LogInformation($"Client disconnected: {clientId}");
        }
    }

    public async Task BroadcastMessage(GameMessage message, string? excludeClientId = null)
    {
        var json = JsonConvert.SerializeObject(message);
        var tasks = _clients.Values
            .Where(c => c.Id != excludeClientId && c.IsConnected)
            .Select(c => c.SendMessage(json))
            .ToArray();

        await Task.WhenAll(tasks);
    }

    public async Task SendMessageToClient(string clientId, GameMessage message)
    {
        if (_clients.TryGetValue(clientId, out var client))
        {
            var json = JsonConvert.SerializeObject(message);
            await client.SendMessage(json);
        }
    }

    public async Task HandleClientMessage(string clientId, string message)
    {
        try
        {
            var gameMessage = JsonConvert.DeserializeObject<GameMessage>(message);
            if (gameMessage != null)
            {
                await ProcessGameMessage(clientId, gameMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing message from client {clientId}");
        }
    }

    private async Task ProcessGameMessage(string clientId, GameMessage message)
    {
        switch (message.Type)
        {
            case MessageType.PlayerJoin:
                await HandlePlayerJoin(clientId, message);
                break;
            case MessageType.PlayerMove:
                await HandlePlayerMove(clientId, message);
                break;
            case MessageType.PlayerAction:
                await HandlePlayerAction(clientId, message);
                break;
            case MessageType.ChatMessage:
                await HandleChatMessage(clientId, message);
                break;
        }
    }

    private async Task HandlePlayerJoin(string clientId, GameMessage message)
    {
        var playerData = JsonConvert.DeserializeObject<PlayerJoinData>(message.Data.ToString()!);
        if (playerData != null)
        {
            var player = new Player
            {
                Id = clientId,
                Name = playerData.PlayerName,
                Position = new Vector3(0, 0, 0),
                CurrentHullDurability = 100,
                LastUpdate = DateTime.UtcNow
            };

            _gameWorld.AddPlayer(player);

            // Oyuncuya mevcut dünya durumunu gönder
            var worldState = new GameMessage
            {
                Type = MessageType.WorldState,
                Data = _gameWorld.GetWorldState()
            };
            await SendMessageToClient(clientId, worldState);

            // Diğer oyunculara yeni oyuncuyu bildir
            var playerJoinedMessage = new GameMessage
            {
                Type = MessageType.PlayerJoined,
                Data = player
            };
            await BroadcastMessage(playerJoinedMessage, clientId);
        }
    }

    private async Task HandlePlayerMove(string clientId, GameMessage message)
    {
        var moveData = JsonConvert.DeserializeObject<PlayerMoveData>(message.Data.ToString()!);
        if (moveData != null && _gameWorld.TryGetPlayer(clientId, out var player))
        {
            // Hareket validasyonu
            if (IsValidMove(player.Position, moveData.NewPosition))
            {
                player.Position = moveData.NewPosition;
                player.LastUpdate = DateTime.UtcNow;

                // Diğer oyunculara hareket bilgisini gönder
                var moveMessage = new GameMessage
                {
                    Type = MessageType.PlayerMoved,
                    Data = new { PlayerId = clientId, Position = moveData.NewPosition }
                };
                await BroadcastMessage(moveMessage, clientId);
            }
        }
    }

    private async Task HandlePlayerAction(string clientId, GameMessage message)
    {
        var actionData = JsonConvert.DeserializeObject<PlayerActionData>(message.Data.ToString()!);
        if (actionData != null && _gameWorld.TryGetPlayer(clientId, out var player))
        {
            // Aksiyon işleme
            var actionResult = await _gameWorld.ProcessPlayerAction(player, actionData);

            if (actionResult.Success)
            {
                // Diğer oyunculara aksiyon sonucunu bildir
                var actionMessage = new GameMessage
                {
                    Type = MessageType.PlayerActionResult,
                    Data = actionResult
                };
                await BroadcastMessage(actionMessage);
            }
        }
    }

    private async Task HandleChatMessage(string clientId, GameMessage message)
    {
        if (_gameWorld.TryGetPlayer(clientId, out var player))
        {
            var chatData = new
            {
                PlayerId = clientId,
                PlayerName = player.Name,
                Message = message.Data.ToString(),
                Timestamp = DateTime.UtcNow
            };

            var chatMessage = new GameMessage
            {
                Type = MessageType.ChatMessage,
                Data = chatData
            };

            await BroadcastMessage(chatMessage);
        }
    }

    private bool IsValidMove(Vector3 previousPosition, Vector3 newPosition)
    {
        // Hareket validasyon mantığı
        var distance = Vector3.Distance(previousPosition, newPosition);
        return distance <= 5.0f; // Maksimum hareket mesafesi
    }

    private void GameUpdate(object? state)
    {
        try
        {
            // Oyun dünyası güncelleme
            _gameWorld.Update();

            // Idle oyuncuları kontrol et
            CheckIdlePlayers();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in game update loop");
        }
    }

    private void CheckIdlePlayers()
    {
        var idleTimeout = TimeSpan.FromMinutes(5);
        var now = DateTime.UtcNow;

        var idlePlayers = _gameWorld.GetPlayers()
            .Where(p => now - p.LastUpdate > idleTimeout)
            .ToList();

        foreach (var player in idlePlayers)
        {
            DisconnectClient(player.Id);
        }
    }

    public override void Dispose()
    {
        _gameUpdateTimer?.Dispose();
        _tcpListener?.Stop();

        foreach (var client in _clients.Values)
        {
            client.Disconnect();
        }

        base.Dispose();
    }
}