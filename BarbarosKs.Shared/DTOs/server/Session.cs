using System;

namespace BarbarosKs.Shared.DTOs.server
{
    public class PlayerSessionData
    {
        public Guid AccountId { get; set; }
        public Guid PlayerId { get; set; }
        public Guid ShipId { get; set; }
        public DateTime ConnectTime { get; set; }
        public DateTime? DisconnectTime { get; set; }
        public bool IsActive { get; set; }
        public string ServerId { get; set; } = string.Empty;
        public DateTime LastActivity { get; set; }
    }
}