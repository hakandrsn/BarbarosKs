using System;
using BarbarosKs.Shared.DTOs.stats;

namespace BarbarosKs.Shared.DTOs.player
{
    /// <summary>
    /// Player session response DTO'su
    /// </summary>
    public class PlayerSessionDto
    {
        /// <summary>
        /// Account ID
        /// </summary>
        public Guid AccountId { get; set; }

        /// <summary>
        /// Player ID
        /// </summary>
        public Guid PlayerId { get; set; }

        /// <summary>
        /// Ship ID
        /// </summary>
        public Guid ShipId { get; set; }

        /// <summary>
        /// Bağlantı zamanı
        /// </summary>
        public DateTime ConnectTime { get; set; }

        /// <summary>
        /// Server ID
        /// </summary>
        public string ServerId { get; set; } = string.Empty;
        
        /// <summary>
        /// Client ip adress
        /// </summary>
        public string ClientIpAddress  { get; set; } = string.Empty; 
    }
} 