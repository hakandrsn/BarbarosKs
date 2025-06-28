// GameServer/Models/GameModels.cs

using System.Numerics;

namespace BarbarosKs.GameServer.Models;

public class GameMessage
{
    public MessageType Type { get; init; }
    public object Data { get; init; } = null!;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public enum MessageType
{
    PlayerJoin,
    PlayerJoined,
    PlayerMove,
    PlayerMoved,
    PlayerAction,
    PlayerActionResult,
    WorldState,
    ChatMessage,
    Disconnect,
    Ping,
    Pong
}

public class Player
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public Vector3 Position { get; set; }
    public float CurrentHullDurability { get; set; }
    public DateTime LastUpdate { get; set; }
    public Dictionary<string, object> Properties { get; set; } = new();
}

public class PlayerJoinData
{
    public string PlayerName { get; init; } = string.Empty;
}

public class PlayerMoveData
{
    public Vector3 NewPosition { get; init; }
    public Vector3 Direction { get; init; }
    public float Speed { get; init; }
}

public class PlayerActionData
{
    public string ActionType { get; init; } = string.Empty;
    public required Vector3 Position { get; init; }
    public string? TargetId { get; init; }
    public Dictionary<string, object> Parameters { get; init; } = new();
}

public class ActionResult
{
    public bool Success { get; init; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
}