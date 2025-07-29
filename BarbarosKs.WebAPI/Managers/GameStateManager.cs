using System.Collections.Concurrent;
using System.Text.Json;
using BarbarosKs.Shared.DTOs.server;
using StackExchange.Redis;
using BarbarosKs.WebAPI.World;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// MMO oyunu için global game state yönetimi
    /// Redis ile multi-server synchronization
    /// </summary>
    public class GameStateManager
    {
        private readonly ILogger<GameStateManager> _logger;
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _database;
        private readonly ISubscriber _subscriber;
        private readonly GameWorld _gameWorld;
        private readonly ShipStatsManager _statsManager;

        // Server instance tracking
        private readonly string _serverId;
        private readonly ConcurrentDictionary<string, DateTime> _activeServers = new();
        
        // Player session tracking
        private readonly ConcurrentDictionary<Guid, PlayerSession> _playerSessions = new();
        
        // Ship position sync
        private readonly ConcurrentDictionary<Guid, ShipPosition> _shipPositions = new();
        
        // Redis keys
        private const string SERVER_HEARTBEAT_KEY = "server:heartbeat:{0}";
        private const string PLAYER_SESSION_KEY = "player:session:{0}";
        private const string SHIP_POSITION_KEY = "ship:position:{0}";
        private const string GLOBAL_STATS_KEY = "global:stats";
        
        // Redis channels
        private const string SHIP_POSITION_CHANNEL = "ship:position:updates";
        private const string PLAYER_ACTION_CHANNEL = "player:action:broadcast";
        private const string SERVER_EVENT_CHANNEL = "server:events";

        private Timer? _heartbeatTimer;
        private Timer? _cleanupTimer;

        public GameStateManager(
            ILogger<GameStateManager> logger,
            IConnectionMultiplexer redis,
            GameWorld gameWorld,
            ShipStatsManager statsManager)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _redis = redis ?? throw new ArgumentNullException(nameof(redis));
            _database = _redis.GetDatabase();
            _subscriber = _redis.GetSubscriber();
            _gameWorld = gameWorld ?? throw new ArgumentNullException(nameof(gameWorld));
            _statsManager = statsManager ?? throw new ArgumentNullException(nameof(statsManager));
            
            _serverId = Environment.MachineName + "_" + Environment.ProcessId;
            
            InitializeSubscriptions();
            StartHeartbeat();
            StartCleanupTimer();
        }

        /// <summary>
        /// Server heartbeat başlatır (cluster için)
        /// </summary>
        private void StartHeartbeat()
        {
            _heartbeatTimer = new Timer(async _ => await SendHeartbeatAsync(), null, 
                TimeSpan.Zero, TimeSpan.FromSeconds(30));
        }

        /// <summary>
        /// Server heartbeat gönderir
        /// </summary>
        private async Task SendHeartbeatAsync()
        {
            try
            {
                var heartbeat = new ServerHeartbeat
                {
                    ServerId = _serverId,
                    Timestamp = DateTime.UtcNow,
                    ActivePlayers = _playerSessions.Count,
                    ActiveShips = _gameWorld.GetActiveShips().Count(),
                    ServerLoad = CalculateServerLoad()
                };

                var key = string.Format(SERVER_HEARTBEAT_KEY, _serverId);
                await _database.StringSetAsync(key, JsonSerializer.Serialize(heartbeat), TimeSpan.FromMinutes(2));
                
                // Global stats güncelle
                await UpdateGlobalStatsAsync();
                
                _logger.LogDebug("Server heartbeat sent: {Players} players, {Ships} ships", 
                    heartbeat.ActivePlayers, heartbeat.ActiveShips);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending server heartbeat");
            }
        }

        /// <summary>
        /// Server load hesaplar
        /// </summary>
        private float CalculateServerLoad()
        {
            var playerCount = _playerSessions.Count;
            var maxPlayers = 1000; // Server capacity
            return (float)playerCount / maxPlayers * 100;
        }

        /// <summary>
        /// Oyuncu session'ını başlatır
        /// </summary>
        public async Task StartPlayerSessionAsync(Guid playerId, Guid shipId, string connectionId)
        {
            try
            {
                var session = new PlayerSession
                {
                    PlayerId = playerId,
                    ShipId = shipId,
                    ConnectionId = connectionId,
                    ServerId = _serverId,
                    LoginTime = DateTime.UtcNow,
                    LastActivity = DateTime.UtcNow,
                    IsOnline = true
                };

                _playerSessions.TryAdd(playerId, session);

                // Redis'e kaydet
                var key = string.Format(PLAYER_SESSION_KEY, playerId);
                await _database.StringSetAsync(key, JsonSerializer.Serialize(session), TimeSpan.FromHours(24));

                // Ship stats'ını pre-calculate et
                _ = Task.Run(async () => await _statsManager.GetRealTimeStatsAsync(shipId));

                _logger.LogInformation("Player session started: {PlayerId} on server {ServerId}", playerId, _serverId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting player session for {PlayerId}", playerId);
            }
        }

        /// <summary>
        /// Player session oluşturur (SetActiveShip için)
        /// </summary>
        public async Task CreatePlayerSessionAsync(PlayerSessionData sessionData)
        {
            try
            {
                // Memory'de session'ı sakla
                var session = new PlayerSession
                {
                    PlayerId = sessionData.PlayerId,
                    ShipId = sessionData.ShipId,
                    ConnectionId = sessionData.ServerId, // Server ID'yi connection ID olarak kullan
                    ServerId = sessionData.ServerId,
                    LoginTime = sessionData.ConnectTime,
                    LastActivity = sessionData.ConnectTime,
                    IsOnline = true
                };

                _playerSessions.TryAdd(sessionData.PlayerId, session);

                // Redis'e kaydet
                var key = string.Format(PLAYER_SESSION_KEY, sessionData.PlayerId);
                await _database.StringSetAsync(key, JsonSerializer.Serialize(session), TimeSpan.FromHours(24));

                // Ship stats'ını pre-calculate et
                _ = Task.Run(async () => await _statsManager.GetRealTimeStatsAsync(sessionData.ShipId));

                _logger.LogInformation("Player session created: AccountId={AccountId}, PlayerId={PlayerId}, ShipId={ShipId}", 
                    sessionData.AccountId, sessionData.PlayerId, sessionData.ShipId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating player session for {PlayerId}", sessionData.PlayerId);
            }
        }

        /// <summary>
        /// Oyuncu session'ını sonlandırır
        /// </summary>
        public async Task EndPlayerSessionAsync(Guid playerId)
        {
            try
            {
                if (_playerSessions.TryRemove(playerId, out var session))
                {
                    session.IsOnline = false;
                    session.LogoutTime = DateTime.UtcNow;

                    // Redis'te session'ı güncelle (log için)
                    var key = string.Format(PLAYER_SESSION_KEY, playerId);
                    await _database.StringSetAsync(key, JsonSerializer.Serialize(session), TimeSpan.FromDays(1));
                    
                    // Ship'i world'den kaldır
                    var removedShips = _gameWorld.RemoveShipsByPlayer(playerId);
                    
                    // Position tracking'den temizle
                    _shipPositions.TryRemove(session.ShipId, out _);

                    _logger.LogInformation("Player session ended: {PlayerId}, duration: {Duration}", 
                        playerId, DateTime.UtcNow - session.LoginTime);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error ending player session for {PlayerId}", playerId);
            }
        }

        /// <summary>
        /// Oyuncu activity günceller
        /// </summary>
        public async Task UpdatePlayerActivityAsync(Guid playerId)
        {
            if (_playerSessions.TryGetValue(playerId, out var session))
            {
                session.LastActivity = DateTime.UtcNow;
                
                // Her 5 dakikada bir Redis'e sync et
                var timeSinceLastSync = DateTime.UtcNow - session.LastRedisSync;
                if (timeSinceLastSync > TimeSpan.FromMinutes(5))
                {
                    session.LastRedisSync = DateTime.UtcNow;
                    var key = string.Format(PLAYER_SESSION_KEY, playerId);
                    await _database.StringSetAsync(key, JsonSerializer.Serialize(session), TimeSpan.FromHours(24));
                }
            }
        }

        /// <summary>
        /// Ship position'ını günceller ve Redis'e broadcast eder
        /// </summary>
        public async Task UpdateShipPositionAsync(Guid shipId, ShipPosition position)
        {
            try
            {
                _shipPositions.AddOrUpdate(shipId, position, (key, oldPos) => position);

                // Significant change kontrolü (optimize etmek için)
                if (IsSignificantPositionChange(shipId, position))
                {
                    // Redis'e kaydet
                    var key = string.Format(SHIP_POSITION_KEY, shipId);
                    await _database.StringSetAsync(key, JsonSerializer.Serialize(position), TimeSpan.FromMinutes(10));

                    // Diğer server'lara broadcast et
                    await _subscriber.PublishAsync(SHIP_POSITION_CHANNEL, JsonSerializer.Serialize(new
                    {
                        ShipId = shipId,
                        Position = position,
                        ServerId = _serverId,
                        Timestamp = DateTime.UtcNow
                    }));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating ship position for {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Position değişikliğinin önemli olup olmadığını kontrol eder
        /// </summary>
        private bool IsSignificantPositionChange(Guid shipId, ShipPosition newPosition)
        {
            if (!_shipPositions.TryGetValue(shipId, out var lastPosition))
                return true;

            var distance = System.Numerics.Vector3.Distance(lastPosition.Position, newPosition.Position);
            var rotationDiff = System.Numerics.Quaternion.Dot(lastPosition.Rotation, newPosition.Rotation);
            
            return distance > 0.5f || Math.Abs(rotationDiff) < 0.98f; // ~11 degrees
        }

        /// <summary>
        /// Redis subscriptions başlatır
        /// </summary>
        private void InitializeSubscriptions()
        {
            // Ship position updates
            _subscriber.Subscribe(SHIP_POSITION_CHANNEL, (channel, message) =>
            {
                _ = Task.Run(async () => await HandleShipPositionUpdateAsync(message));
            });

            // Player actions
            _subscriber.Subscribe(PLAYER_ACTION_CHANNEL, (channel, message) =>
            {
                _ = Task.Run(async () => await HandlePlayerActionBroadcastAsync(message));
            });

            // Server events
            _subscriber.Subscribe(SERVER_EVENT_CHANNEL, (channel, message) =>
            {
                _ = Task.Run(async () => await HandleServerEventAsync(message));
            });
        }

        private async Task HandleShipPositionUpdateAsync(string message)
        {
            try
            {
                var update = JsonSerializer.Deserialize<ShipPositionUpdate>(message);
                if (update != null && update.ServerId != _serverId)
                {
                    // Başka server'dan gelen position update'i local game world'e uygula
                    _logger.LogDebug("Received ship position update from server {ServerId} for ship {ShipId}", 
                        update.ServerId, update.ShipId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling ship position update");
            }
        }

        private async Task HandlePlayerActionBroadcastAsync(string message)
        {
            try
            {
                var action = JsonSerializer.Deserialize<PlayerActionBroadcast>(message);
                if (action != null && action.ServerId != _serverId)
                {
                    // Cross-server player action handling
                    _logger.LogDebug("Received player action from server {ServerId}: {ActionType}", 
                        action.ServerId, action.ActionType);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling player action broadcast");
            }
        }

        private async Task HandleServerEventAsync(string message)
        {
            try
            {
                var serverEvent = JsonSerializer.Deserialize<ServerEvent>(message);
                if (serverEvent != null)
                {
                    _logger.LogInformation("Server event received: {EventType} from {ServerId}", 
                        serverEvent.EventType, serverEvent.ServerId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling server event");
            }
        }

        /// <summary>
        /// Cleanup timer başlatır
        /// </summary>
        private void StartCleanupTimer()
        {
            _cleanupTimer = new Timer(async _ => await PerformCleanupAsync(), null,
                TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5));
        }

        /// <summary>
        /// Expired session'ları ve eski verileri temizler
        /// </summary>
        private async Task PerformCleanupAsync()
        {
            try
            {
                var now = DateTime.UtcNow;
                var expiredSessions = _playerSessions.Where(kvp => 
                    now - kvp.Value.LastActivity > TimeSpan.FromMinutes(30)).ToList();

                foreach (var (playerId, session) in expiredSessions)
                {
                    await EndPlayerSessionAsync(playerId);
                    _logger.LogInformation("Cleaned up expired session for player {PlayerId}", playerId);
                }

                // Expired ship positions temizle
                var expiredPositions = _shipPositions.Where(kvp => 
                    now - kvp.Value.Timestamp > TimeSpan.FromMinutes(15)).ToList();

                foreach (var (shipId, _) in expiredPositions)
                {
                    _shipPositions.TryRemove(shipId, out _);
                }

                if (expiredSessions.Any() || expiredPositions.Any())
                {
                    _logger.LogDebug("Cleanup completed: {ExpiredSessions} sessions, {ExpiredPositions} positions", 
                        expiredSessions.Count, expiredPositions.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during cleanup");
            }
        }

        /// <summary>
        /// Global istatistikleri günceller
        /// </summary>
        private async Task UpdateGlobalStatsAsync()
        {
            try
            {
                var stats = new GlobalGameStats
                {
                    TotalOnlinePlayers = _playerSessions.Count,
                    TotalActiveShips = _gameWorld.GetActiveShips().Count(),
                    ActiveServers = _activeServers.Count,
                    LastUpdated = DateTime.UtcNow
                };

                await _database.StringSetAsync(GLOBAL_STATS_KEY, JsonSerializer.Serialize(stats), TimeSpan.FromMinutes(10));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating global stats");
            }
        }

        /// <summary>
        /// Global istatistikleri getirir
        /// </summary>
        public async Task<GlobalGameStats?> GetGlobalStatsAsync()
        {
            try
            {
                var value = await _database.StringGetAsync(GLOBAL_STATS_KEY);
                return value.HasValue ? JsonSerializer.Deserialize<GlobalGameStats>(value) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting global stats");
                return null;
            }
        }

        public PlayerSession? GetPlayerSession(Guid playerId)
        {
            return _playerSessions.TryGetValue(playerId, out var session) ? session : null;
        }

        public IEnumerable<PlayerSession> GetAllActiveSessions()
        {
            return _playerSessions.Values.Where(s => s.IsOnline);
        }

        public ShipPosition? GetShipPosition(Guid shipId)
        {
            return _shipPositions.TryGetValue(shipId, out var position) ? position : null;
        }

        public void Dispose()
        {
            _heartbeatTimer?.Dispose();
            _cleanupTimer?.Dispose();
        }
    }

    #region Supporting Classes

    public class PlayerSession
    {
        public Guid PlayerId { get; set; }
        public Guid ShipId { get; set; }
        public string ConnectionId { get; set; } = string.Empty;
        public string ServerId { get; set; } = string.Empty;
        public DateTime LoginTime { get; set; }
        public DateTime LastActivity { get; set; }
        public DateTime LastRedisSync { get; set; }
        public DateTime? LogoutTime { get; set; }
        public bool IsOnline { get; set; }
    }

    public class ShipPosition
    {
        public System.Numerics.Vector3 Position { get; set; }
        public System.Numerics.Quaternion Rotation { get; set; }
        public System.Numerics.Vector3 Velocity { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class ServerHeartbeat
    {
        public string ServerId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public int ActivePlayers { get; set; }
        public int ActiveShips { get; set; }
        public float ServerLoad { get; set; }
    }

    public class ShipPositionUpdate
    {
        public Guid ShipId { get; set; }
        public ShipPosition Position { get; set; } = null!;
        public string ServerId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class PlayerActionBroadcast
    {
        public Guid PlayerId { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string ActionData { get; set; } = string.Empty;
        public string ServerId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class ServerEvent
    {
        public string EventType { get; set; } = string.Empty;
        public string EventData { get; set; } = string.Empty;
        public string ServerId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class GlobalGameStats
    {
        public int TotalOnlinePlayers { get; set; }
        public int TotalActiveShips { get; set; }
        public int ActiveServers { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    #endregion
} 