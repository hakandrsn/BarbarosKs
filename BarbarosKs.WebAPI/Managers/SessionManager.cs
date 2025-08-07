using System.Text.Json;
using BarbarosKs.Shared.DTOs.player;
using BarbarosKs.WebAPI.Redis;

namespace BarbarosKs.WebAPI.Managers;

public class SessionManager(
    ILogger<SessionManager> logger,
    RedisManager redisManager)
{
    private readonly ILogger<SessionManager> _logger = logger;
    private readonly RedisManager _redisManager = redisManager;

    /// <summary>
    /// Creates a new player session, handles concurrent logins, and updates all relevant stats.
    /// </summary>
    /// <returns>The created player session DTO.</returns>
    public async Task<PlayerSessionDto> CreateSessionAsync(Guid accountId, Guid playerId, Guid shipId, string serverId,
        string clientIpAddress)
    {
        var newSession = new PlayerSessionDto
        {
            AccountId = accountId,
            PlayerId = playerId,
            ShipId = shipId,
            ServerId = serverId,
            ClientIpAddress = clientIpAddress,
            ConnectTime = DateTime.UtcNow
        };

        var batch = _redisManager.CreateBatch();

        var sessionKey = RedisKeyManager.GetPlayerSessionKey(playerId);
        var sessionJson = JsonSerializer.Serialize(newSession);
        batch.StringSetAsync(sessionKey, sessionJson, TimeSpan.FromHours(6));

        var serverPlayersKey = RedisKeyManager.GetServerPlayersKey(serverId);
        batch.SetAddAsync(serverPlayersKey, playerId.ToString());

        var globalStatsKey = RedisKeyManager.GetGlobalStatsKey();
        batch.HashIncrementAsync(globalStatsKey, "TotalOnlinePlayers", 1);

        batch.Execute();

        _logger.LogInformation("✅ Session created for Player {PlayerId} with Ship {ShipId} on Server {ServerId}.",
            playerId, shipId, serverId);
        return newSession;
    }

    /// <summary>
    /// Ends a player session and cleans up all associated data (session AND ship cache) and stats.
    /// </summary>
    public async Task<string?> EndSessionAsync(Guid playerId)
    {
        var sessionKey = RedisKeyManager.GetPlayerSessionKey(playerId);
        var session = await _redisManager.GetAsync<PlayerSessionDto>(sessionKey);

        if (session == null)
        {
            _logger.LogWarning("Attempted to end a session that does not exist for Player {PlayerId}.", playerId);
            return null;
        }

        var sessionServerId = session.ServerId;
        var sessionShipId = session.ShipId;

        var batch = _redisManager.CreateBatch();
        batch.KeyDeleteAsync(sessionKey);
        var serverPlayersKey = RedisKeyManager.GetServerPlayersKey(sessionServerId);
        batch.SetRemoveAsync(serverPlayersKey, playerId.ToString());
        var globalStatsKey = RedisKeyManager.GetGlobalStatsKey();
        batch.HashIncrementAsync(globalStatsKey, "TotalOnlinePlayers", -1);
        batch.Execute();

        // Oturumla ilişkili geminin tüm Redis verilerini temizle.
        await CleanupShipCacheAsync(sessionShipId);

        _logger.LogInformation(
            "👋 Session and associated ship data ended for Player {PlayerId} from Server {ServerId}.", playerId,
            sessionServerId);
        return sessionServerId;
    }

    private async Task CleanupShipCacheAsync(Guid shipId)
    {
        var keysToDelete = RedisKeyManager.GetAllShipKeys(shipId);
        var deletedCount = await _redisManager.DeleteAsync(keysToDelete);
        _logger.LogInformation("🧹 Cleaned up {Count} Redis keys for ShipId: {ShipId}", deletedCount, shipId);
    }
}