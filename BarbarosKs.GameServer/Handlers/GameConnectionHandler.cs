using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Models;
using BarbarosKs.GameServer.World;

namespace BarbarosKs.GameServer.Handlers;

public class GameConnectionHandler(
    ILogger<GameConnectionHandler> logger,
    GameWorld gameWorld,
    IConfiguration configuration)
    : IGameMessageHandler
{
    private readonly ConcurrentDictionary<string, GameClient> _clients = new();
    private TcpListener? _tcpListener;
    private readonly int _port = configuration.GetValue<int>("GameServer:Port", 9999);
    private bool _isRunning;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _tcpListener = new TcpListener(IPAddress.Any, _port);
        _tcpListener.Start();
        _isRunning = true;

        logger.LogInformation("Game server started on port {Port}", _port);

        while (_isRunning && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                var tcpClient = await _tcpListener.AcceptTcpClientAsync(cancellationToken);
                var clientId = Guid.NewGuid().ToString();
                var gameClient = new GameClient(clientId, tcpClient, this);

                if (!_clients.TryAdd(clientId, gameClient)) continue;
                logger.LogInformation($"Client connected: {clientId}");
                _ = Task.Run(() => HandleClientAsync(gameClient), cancellationToken);
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error accepting client connection");
            }
        }
    }

    public void Stop()
    {
        _isRunning = false;
        _tcpListener?.Stop();

        foreach (var client in _clients.Values)
        {
            client.Disconnect();
        }

        _clients.Clear();
    }

    private async Task HandleClientAsync(GameClient client)
    {
        try
        {
            await client.StartReceiving();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling client {ClientId}", client.Id);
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
            gameWorld.RemovePlayer(clientId);
            logger.LogInformation($"Client disconnected: {clientId}");
        }
    }

    public async Task BroadcastMessageAsync(GameMessage message, string? excludeClientId = null)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(message);
        var tasks = _clients.Values
            .Where(c => c.Id != excludeClientId && c.IsConnected)
            .Select(c => c.SendMessage(json))
            .ToArray();

        await Task.WhenAll(tasks);
    }

    public async Task SendMessageToClientAsync(string clientId, GameMessage message)
    {
        if (_clients.TryGetValue(clientId, out var client))
        {
            var json = System.Text.Json.JsonSerializer.Serialize(message);
            await client.SendMessage(json);
        }
    }

    public async Task HandleClientMessage(string clientId, string message)
    {
        try
        {
            var gameMessage = System.Text.Json.JsonSerializer.Deserialize<GameMessage>(message);
            if (gameMessage != null)
            {
                await ProcessGameMessageAsync(clientId, gameMessage);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"Error processing message from client {clientId}");
        }
    }

    private async Task ProcessGameMessageAsync(string clientId, GameMessage message)
    {
        switch (message.Type)
        {
            case MessageType.PlayerJoin:
                await HandlePlayerJoinAsync(clientId, message);
                break;
            case MessageType.PlayerMove:
                await HandlePlayerMoveAsync(clientId, message);
                break;
            case MessageType.PlayerAction:
                await HandlePlayerActionAsync(clientId, message);
                break;
            case MessageType.ChatMessage:
                await HandleChatMessageAsync(clientId, message);
                break;
            case MessageType.PlayerJoined:
            case MessageType.PlayerMoved:
            case MessageType.PlayerActionResult:
            case MessageType.WorldState:
            case MessageType.Disconnect:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private async Task HandlePlayerJoinAsync(string clientId, GameMessage message)
    {
        var playerData = System.Text.Json.JsonSerializer.Deserialize<PlayerJoinData>(message.Data.ToString()!);
        if (playerData != null)
        {
            var player = new Player
            {
                Id = clientId,
                Name = playerData.PlayerName,
                LastUpdate = DateTime.UtcNow
            };

            gameWorld.AddPlayer(player);

            var worldState = new GameMessage
            {
                Type = MessageType.WorldState,
                Data = gameWorld.GetWorldState()
            };
            await SendMessageToClientAsync(clientId, worldState);

            var playerJoinedMessage = new GameMessage
            {
                Type = MessageType.PlayerJoined,
                Data = player
            };
            await BroadcastMessageAsync(playerJoinedMessage, clientId);
        }
    }

    private async Task HandlePlayerMoveAsync(string clientId, GameMessage message)
    {
        var moveData = System.Text.Json.JsonSerializer.Deserialize<PlayerMoveData>(message.Data.ToString()!);
        if (moveData != null && gameWorld.TryGetPlayer(clientId, out var player))
        {
            if (IsValidMove(player.Position, moveData.NewPosition))
            {
                player.Position = moveData.NewPosition;
                player.LastUpdate = DateTime.UtcNow;

                var moveMessage = new GameMessage
                {
                    Type = MessageType.PlayerMoved,
                    Data = new { PlayerId = clientId, Position = moveData.NewPosition }
                };
                await BroadcastMessageAsync(moveMessage, clientId);
            }
        }
    }

    private async Task HandlePlayerActionAsync(string clientId, GameMessage message)
    {
        var actionData = System.Text.Json.JsonSerializer.Deserialize<PlayerActionData>(message.Data.ToString()!);
        if (actionData != null && gameWorld.TryGetPlayer(clientId, out var player))
        {
            var actionResult = await gameWorld.ProcessPlayerAction(player, actionData);

            if (actionResult.Success)
            {
                var actionMessage = new GameMessage
                {
                    Type = MessageType.PlayerActionResult,
                    Data = actionResult
                };
                await BroadcastMessageAsync(actionMessage);
            }
        }
    }

    private async Task HandleChatMessageAsync(string clientId, GameMessage message)
    {
        if (gameWorld.TryGetPlayer(clientId, out var player))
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

            await BroadcastMessageAsync(chatMessage);
        }
    }

    private static bool IsValidMove(System.Numerics.Vector3 currentPosition, System.Numerics.Vector3 newPosition)
    {
        var distance = System.Numerics.Vector3.Distance(currentPosition, newPosition);
        return distance <= 5.0f;
    }
}