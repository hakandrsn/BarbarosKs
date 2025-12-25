using System;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Common Request/Response DTOs
    /// </summary>

    // Connection Requests
    public class ConnectionRequestDto
    {
        // Example ShipId for testing 
        [System.ComponentModel.DefaultValue("65fac332-49c9-4ec0-999d-26e8d58b7be2")] 
        public Guid ShipId { get; set; }
        public string? PreferredRegion { get; set; }
    }
    
    public class DisconnectRequestDto
    {
        public Guid PlayerId { get; set; }
        public string? Reason { get; set; }
    }
    
    public class ConnectionResponseDto
    {
        public bool Success { get; set; }
        public string ServerId { get; set; } = string.Empty;
        public string ServerHost { get; set; } = string.Empty;
        public int ServerPort { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public long ConnectionTime { get; set; }
        public PlayerSessionDto? PlayerSession { get; set; }
        public ShipStatsDto? ShipStats { get; set; }
        public ShipData? ShipData { get; set; }
    }
}