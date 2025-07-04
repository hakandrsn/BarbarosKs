// GameServer/Models/GameModels.cs

using System.Numerics;

namespace BarbarosKs.GameServer.Models;

public class GameMessage
{
    public MessageType Type { get; init; }
    public object Data { get; init; } = null!;
    public string DataJson { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public enum MessageType
{
    // Player Messages
    PlayerJoin,
    PlayerJoined,
    PlayerMove,
    PlayerMoved,
    PlayerAction,
    PlayerActionResult,
    PlayerDisconnect,
    
    // World Messages
    WorldState,
    WorldStateUpdate,
    
    // Combat Messages
    AttackAction,
    AttackResult,
    DamageDealt,
    AbilityUsed,
    CombatStateChanged,
    
    // Stats Messages
    StatsUpdate,
    StatsRequest,
    StatsResponse,
    
    // Communication
    ChatMessage,
    ServerAnnouncement,
    
    // System Messages
    Ping,
    Pong,
    Disconnect,
    
    // Transform Updates
    S2C_TransformUpdate,
    C2S_TransformUpdate,
    
    // Action Processing
    C2S_PlayerAction,
    S2C_ActionResult,
    S2C_ActionFailed,
    
    // Health & Status
    S2C_HealthUpdate,
    S2C_StatusUpdate,
    
    // Server Events
    ServerEvent,
    GlobalStats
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

// MMO Message Data Types

public class AttackActionData
{
    public string AttackType { get; init; } = string.Empty;
    public string TargetId { get; init; } = string.Empty;
    public Vector3 Position { get; init; }
    public Vector3 Direction { get; init; }
}

public class AttackResultData
{
    public bool Success { get; init; }
    public float Damage { get; init; }
    public bool IsCritical { get; init; }
    public string AttackerId { get; init; } = string.Empty;
    public string TargetId { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public class DamageDealtData
{
    public string AttackerId { get; init; } = string.Empty;
    public string TargetId { get; init; } = string.Empty;
    public float Damage { get; init; }
    public bool IsCritical { get; init; }
    public string DamageType { get; init; } = string.Empty;
    public Vector3 Position { get; init; }
}

public class AbilityUsedData
{
    public string PlayerId { get; init; } = string.Empty;
    public string AbilityType { get; init; } = string.Empty;
    public string? TargetId { get; init; }
    public Vector3 Position { get; init; }
    public Dictionary<string, object> Parameters { get; init; } = new();
}

public class StatsUpdateData
{
    public string ShipId { get; init; } = string.Empty;
    public Dictionary<string, float> Stats { get; init; } = new();
    public Dictionary<string, float> CrewBonuses { get; init; } = new();
    public Dictionary<string, float> EquipmentBonuses { get; init; } = new();
    public Dictionary<string, float> CannonballBonuses { get; init; } = new();
    public DateTime LastCalculated { get; init; }
}

public class HealthUpdateData
{
    public string ShipId { get; init; } = string.Empty;
    public float CurrentHull { get; init; }
    public float MaxHull { get; init; }
    public float CurrentVigor { get; init; }
    public float MaxVigor { get; init; }
    public bool IsSinking { get; init; }
}

public class StatusUpdateData
{
    public string ShipId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public Dictionary<string, object> Properties { get; init; } = new();
}

public class ServerEventData
{
    public string EventType { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public Dictionary<string, object> Data { get; init; } = new();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

public class GlobalStatsData
{
    public int TotalOnlinePlayers { get; init; }
    public int TotalActiveShips { get; init; }
    public int ActiveServers { get; init; }
    public DateTime LastUpdated { get; init; }
}

// AOI System Messages
public class AOIUpdateData
{
    public Guid PlayerId { get; init; }
    public List<AOIShipData> EnteredShips { get; init; } = new();
    public List<Guid> ExitedShips { get; init; } = new();
    public Vector3 AOICenter { get; init; }
    public float AOIRadius { get; init; }
}

public class AOIShipData
{
    public Guid ShipId { get; init; }
    public Guid PlayerId { get; init; }
    public string Name { get; init; } = string.Empty;
    public Vector3 Position { get; init; }
    public float Distance { get; init; }
    public bool IsInCombat { get; init; }
    public string PlayerName { get; init; } = string.Empty;
    public int Level { get; init; }
    public string ShipType { get; init; } = string.Empty;
}

// Ammo System Messages
public class AmmoStatusData
{
    public Guid ShipId { get; init; }
    public int CurrentAmmo { get; init; }
    public int TotalAmmo { get; init; }
    public int SelectedCannonballType { get; init; }
    public Dictionary<int, int> CannonballTypes { get; init; } = new();
    public bool IsReloading { get; init; }
    public double ReloadTimeRemaining { get; init; }
    public float AmmoPercentage { get; init; }
}

public class AmmoConsumedData
{
    public Guid ShipId { get; init; }
    public int CannonballTypeUsed { get; init; }
    public int RemainingAmmo { get; init; }
    public double ReloadTimeSeconds { get; init; }
}

// Ability System Messages
public class AbilityInfoData
{
    public Guid ShipId { get; init; }
    public List<AbilityInfo> AvailableAbilities { get; init; } = new();
    public Dictionary<string, double> CooldownsRemaining { get; init; } = new();
}

public class AbilityInfo
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public double CooldownSeconds { get; init; }
    public int VigorCost { get; init; }
    public float Range { get; init; }
    public string AbilityType { get; init; } = string.Empty;
    public bool IsAvailable { get; init; }
}

// Performance Monitoring
public class PerformanceMetricsData
{
    public DateTime Timestamp { get; init; }
    public AOIStatistics AOIStats { get; init; } = new();
    public AmmoStatistics AmmoStats { get; init; } = new();
    public AbilityStatistics AbilityStats { get; init; } = new();
}

public class AOIStatistics
{
    public int TotalTrackedPlayers { get; init; }
    public int TotalVisibleShips { get; init; }
    public float AverageVisibleShipsPerPlayer { get; init; }
    public float AOIRadius { get; init; }
}

public class AmmoStatistics
{
    public int TotalTrackedShips { get; init; }
    public int TotalAmmo { get; init; }
    public float AverageAmmoPerShip { get; init; }
    public int ShipsCurrentlyReloading { get; init; }
}

public class AbilityStatistics
{
    public int TotalTrackedShips { get; init; }
    public int TotalActiveBuffs { get; init; }
    public string MostUsedAbility { get; init; } = string.Empty;
}