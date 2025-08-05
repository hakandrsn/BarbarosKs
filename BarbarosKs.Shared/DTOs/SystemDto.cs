using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// System Monitoring & Redis Management DTOs
    /// </summary>
    
    public class RedisStatusDto
    {
        public bool IsConnected { get; set; }
        public int ConnectionCount { get; set; }
        public string[] EndPoints { get; set; } = Array.Empty<string>();
        public Dictionary<string, string> ServerInfo { get; set; } = new Dictionary<string, string>();
        public int DatabaseCount { get; set; }
        public DateTime LastPing { get; set; }
        public double PingTime { get; set; }
        public bool IsResponsive { get; set; }
    }

    public class SystemStatusDto
    {
        public DateTime Timestamp { get; set; }
        public int ProcessId { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public long MemoryUsage { get; set; }
        public TimeSpan CpuTime { get; set; }
        public int ThreadCount { get; set; }
        public int HandleCount { get; set; }
        public bool IsRedisConnected { get; set; }
        public string Environment { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public string OsVersion { get; set; } = string.Empty;
        public int ProcessorCount { get; set; }
    }

    public class RedisCacheStatsDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalKeys { get; set; }
        public int ShipStatsCacheCount { get; set; }
        public int PlayerSessionCacheCount { get; set; }
    }

    public class RedisTestDto
    {
        public DateTime Timestamp { get; set; }
        public bool WriteTest { get; set; }
        public bool ReadTest { get; set; }
        public bool DeleteTest { get; set; }
        public bool IsConnected { get; set; }
        public TimeSpan PingTime { get; set; }
    }

    public class RedisKeysDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalKeys { get; set; }
        public List<RedisKeyInfo> Keys { get; set; } = new List<RedisKeyInfo>();
    }

    public class RedisKeyInfo
    {
        public string Key { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public double TTL { get; set; }
        public string Value { get; set; } = string.Empty;
        public int Size { get; set; }
    }

    public class RedisShipStatsDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalShipStats { get; set; }
        public List<ShipStatInfo> ShipStats { get; set; } = new List<ShipStatInfo>();
    }

    public class ShipStatInfo
    {
        public string Key { get; set; } = string.Empty;
        public string ShipId { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public double TTL { get; set; }
        public int Size { get; set; }
    }

    public class RedisPlayerSessionsDto
    {
        public DateTime Timestamp { get; set; }
        public bool IsConnected { get; set; }
        public int TotalPlayerSessions { get; set; }
        public List<PlayerSessionInfo> PlayerSessions { get; set; } = new List<PlayerSessionInfo>();
    }

    public class PlayerSessionInfo
    {
        public string Key { get; set; } = string.Empty;
        public string PlayerId { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public double TTL { get; set; }
        public int Size { get; set; }
    }

    public class ServerHeartbeatDto
    {
        public string ServerId { get; set; } = string.Empty;
        public string ServerName { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
        public int Port { get; set; }
        public int CurrentPlayers { get; set; }
        public int MaxPlayers { get; set; }
        public bool IsActive { get; set; }
        public bool IsHealthy { get; set; }
        public DateTime LastHeartbeat { get; set; }
        public string Region { get; set; } = string.Empty;
    }

    public class ServerStatusDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string HostName { get; set; } = string.Empty;
        public int Port { get; set; }
        public int CurrentPlayers { get; set; }
        public int MaxPlayers { get; set; }
        public bool IsActive { get; set; }
        public bool IsHealthy { get; set; }
        public DateTime? LastHeartbeat { get; set; }
        public string Region { get; set; } = string.Empty;
        public double LoadPercentage { get; set; }
        public bool IsOnline { get; set; }
        public bool CanAcceptPlayers { get; set; }
    }
} 