using System.Collections.Concurrent;
using System.Text.Json;
using BarbarosKs.Shared.DTOs.server;
using BarbarosKs.WebAPI.Redis;
using StackExchange.Redis;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// MMO oyunu için global game state yönetimi
    /// Redis ile multi-server synchronization
    /// </summary>
    public class WorldStateManager
    {
        private readonly ILogger<WorldStateManager> _logger;
        private readonly RedisManager _redisManager;
        private readonly string _serverId;
        private readonly Timer _heartbeatTimer;

        public WorldStateManager(ILogger<WorldStateManager> logger, RedisManager redisManager)
        {
            _logger = logger;
            _redisManager = redisManager;
            _serverId = Environment.MachineName + "_" + Guid.NewGuid().ToString("N")[..6];

            // This timer reports that this API instance is alive.
            _heartbeatTimer = new Timer(SendHeartbeat, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30));
            _logger.LogInformation("WorldStateManager initialized for Server Instance: {ServerId}", _serverId);
        }

        /// <summary>
        /// Server heartbeat başlatır (cluster için)
        /// </summary>
        private async void SendHeartbeat(object? state)
        {
            try
            {
                // We use a Redis Set to keep track of all active API/Game server instances.
                var activeServersKey = RedisKeyManager.GetActiveServersKey();
                await _redisManager.AddToSetAsync(activeServersKey, _serverId);
                // We also set an expiry on our own key to automatically de-register if this instance crashes.
                await _redisManager.SetTTLAsync(activeServersKey, TimeSpan.FromMinutes(2));
                _logger.LogDebug("Heartbeat sent for Server Instance: {ServerId}", _serverId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send heartbeat for Server Instance: {ServerId}", _serverId);
            }
        }

        /// <summary>
        /// Gets the NPC spawn rules for a specific region.
        /// </summary>
        public NpcSpawnRules GetNpcSpawnRulesForRegion(string regionId)
        {
            // Placeholder: In a real implementation, this would load rules from a database or config file.
            _logger.LogInformation("Fetching NPC spawn rules for Region: {RegionId}", regionId);
            return new NpcSpawnRules
            {
                RegionId = regionId,
                MaxNpcs = 50,
                RespawnTimeSeconds = 180
            };
        }

        /// <summary>
        /// Checks if a global world event (e.g., "Kraken Attack") is currently active.
        /// </summary>
        public async Task<bool> IsWorldEventActiveAsync(Guid eventId)
        {
            var eventKey = RedisKeyManager.GetWorldEventKey(eventId);
            return await _redisManager.ExistsAsync(eventKey);
        }
    }

    public class NpcSpawnRules
    {
        public string RegionId { get; set; } = string.Empty;
        public int MaxNpcs { get; set; }
        public int RespawnTimeSeconds { get; set; }
    }
}