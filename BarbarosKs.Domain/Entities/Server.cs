using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Game server instances for MMO load balancing
    /// </summary>
    [Table("Servers")]
    public class Server
    {
        [Key]
        [Column("Id")]
        public Guid Id { get; private set; } = Guid.NewGuid();

        [Required]
        [Column("Name")]
        [MaxLength(100)]
        public string Name { get; private set; } = string.Empty;

        [Required]
        [Column("HostName")]
        [MaxLength(255)]
        public string HostName { get; private set; } = string.Empty;

        [Required]
        [Column("Port")]
        public int Port { get; private set; }

        [Required]
        [Column("MaxPlayers")]
        public int MaxPlayers { get; private set; }

        [Required]
        [Column("CurrentPlayers")]
        public int CurrentPlayers { get; private set; } = 0;

        [Required]
        [Column("IsActive")]
        public bool IsActive { get; private set; } = true;

        [Required]
        [Column("IsHealthy")]
        public bool IsHealthy { get; private set; } = true;

        [Column("Region")]
        [MaxLength(50)]
        public string? Region { get; private set; }

        [Column("ServerType")]
        [MaxLength(50)]
        public string? ServerType { get; private set; } = "GameServer";

        [Column("LastHeartbeat")]
        public DateTime? LastHeartbeat { get; private set; }

        [Required]
        [Column("CreatedAt")]
        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        [Required]
        [Column("UpdatedAt")]
        public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

        // Private constructor for EF
        private Server() { }

        /// <summary>
        /// Create new server instance
        /// </summary>
        public Server(string name, string hostName, int port, int maxPlayers, string? region = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Server name cannot be empty", nameof(name));
            if (string.IsNullOrWhiteSpace(hostName))
                throw new ArgumentException("Host name cannot be empty", nameof(hostName));
            if (port <= 0 || port > 65535)
                throw new ArgumentException("Port must be between 1 and 65535", nameof(port));
            if (maxPlayers <= 0)
                throw new ArgumentException("Max players must be greater than 0", nameof(maxPlayers));

            Name = name;
            HostName = hostName;
            Port = port;
            MaxPlayers = maxPlayers;
            Region = region;
        }

        /// <summary>
        /// Update server heartbeat and health status
        /// </summary>
        public void UpdateHeartbeat(bool isHealthy = true)
        {
            LastHeartbeat = DateTime.UtcNow;
            IsHealthy = isHealthy;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Set server active/inactive
        /// </summary>
        public void SetActive(bool isActive)
        {
            IsActive = isActive;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Update current player count
        /// </summary>
        public void UpdatePlayerCount(int currentPlayers)
        {
            if (currentPlayers < 0)
                throw new ArgumentException("Current players cannot be negative", nameof(currentPlayers));
            if (currentPlayers > MaxPlayers)
                throw new ArgumentException("Current players cannot exceed max players", nameof(currentPlayers));

            CurrentPlayers = currentPlayers;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Add player to server
        /// </summary>
        public bool TryAddPlayer()
        {
            if (CurrentPlayers >= MaxPlayers || !IsActive || !IsHealthy)
                return false;

            CurrentPlayers++;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Remove player from server
        /// </summary>
        public bool TryRemovePlayer()
        {
            if (CurrentPlayers <= 0)
                return false;

            CurrentPlayers--;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Check if server can accept new players
        /// </summary>
        public bool CanAcceptPlayers => IsActive && IsHealthy && CurrentPlayers < MaxPlayers;

        /// <summary>
        /// Get server load percentage
        /// </summary>
        public double LoadPercentage => MaxPlayers > 0 ? (double)CurrentPlayers / MaxPlayers * 100 : 0;

        /// <summary>
        /// Get server connection string
        /// </summary>
        public string GetConnectionString() => $"{HostName}:{Port}";

        /// <summary>
        /// Check if server is considered online (heartbeat within last 60 seconds)
        /// </summary>
        public bool IsOnline => LastHeartbeat.HasValue && 
                                (DateTime.UtcNow - LastHeartbeat.Value).TotalSeconds < 60;
    }
}