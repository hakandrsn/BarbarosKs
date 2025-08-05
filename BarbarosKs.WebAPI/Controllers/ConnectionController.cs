using BarbarosKs.Shared.DTOs;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Domain.Entities;
using BarbarosKs.WebAPI.Redis;
using BarbarosKs.WebAPI.Managers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using BarbarosKs.Shared.DTOs.player;


namespace BarbarosKs.WebAPI.Controllers
{
    /// <summary>
    /// MMO Connection Management - Server Load Balancing & Player Sessions
    /// </summary>
    [ApiController]
    [Route("api/connection")]
    public class ConnectionController(
        ILogger<ConnectionController> logger,
        GameDbContext context,
        RedisManager redisManager,
        ShipStatsManager shipStatsManager,
        ActiveCannonballManager activeCannonballManager) : ControllerBase
    {
        /// <summary>
        /// Unity Client server bağlantı isteği - Load Balancing ile uygun server döner
        /// </summary>
        [HttpPost("request")]
        public async Task<ActionResult<ApiResponse<ConnectionResponseDto>>> RequestConnection(
            [FromBody] ConnectionRequestDto request)
        {
            var totalStopwatch = Stopwatch.StartNew();
            var requestId = Guid.NewGuid().ToString("N")[..8];

            logger.LogInformation("🌐 CONNECTION REQUEST [ID:{RequestId}] Account: {AccountId}, Ship: {ShipId}",
                requestId, request.AccountId, request.ShipId);

            try
            {
                // ⚡ STEP 1: Validate request
                var validationStopwatch = Stopwatch.StartNew();

                var ship = await context.Ships
                    .Include(s => s.Player)
                    .FirstOrDefaultAsync(s => s.Id == request.ShipId && s.Player.AccountId == request.AccountId);

                if (ship == null)
                {
                    return BadRequest(
                        ApiResponse<ConnectionResponseDto>.ErrorResult("Ship not found or not owned by account"));
                }

                validationStopwatch.Stop();
                logger.LogInformation("✅ [ID:{RequestId}] Validation: {ValidationMs}ms", requestId,
                    validationStopwatch.ElapsedMilliseconds);

                // ⚡ STEP 2: Find best available server
                var serverStopwatch = Stopwatch.StartNew();
                var availableServer = await FindBestServerAsync(request.PreferredRegion);

                if (availableServer == null)
                {
                    return StatusCode(503, ApiResponse<ConnectionResponseDto>.ErrorResult("No servers available"));
                }

                serverStopwatch.Stop();
                logger.LogInformation("🖥️ [ID:{RequestId}] Server Selection: {ServerMs}ms | Server: {ServerName}",
                    requestId, serverStopwatch.ElapsedMilliseconds, availableServer.Name);

                // ⚡ STEP 3: Calculate and cache ship stats
                var statsStopwatch = Stopwatch.StartNew();
                var shipStats = await shipStatsManager.GetRealTimeStatsAsync(request.ShipId);
                statsStopwatch.Stop();

                logger.LogInformation("📊 [ID:{RequestId}] Stats Calculation: {StatsMs}ms", requestId,
                    statsStopwatch.ElapsedMilliseconds);

                // ⚡ STEP 4: Setup player session in Redis
                var sessionStopwatch = Stopwatch.StartNew();

                // Cache ship data
                var shipDataKey = RedisKeyManager.GetShipDataKey(request.ShipId);
                var shipData = new
                {
                    ShipId = ship.Id,
                    PlayerId = ship.PlayerId,
                    Position = new { X = ship.PositionX, Y = ship.PositionY, Z = ship.PositionZ },
                    Rotation = new { X = ship.RotationX, Y = ship.RotationY, Z = ship.RotationZ, W = ship.RotationW },
                    CurrentHull = ship.CurrentHull,
                    MaxHull = ship.MaxHull,
                    CurrentVigor = ship.CurrentVigor,
                    MaxVigor = ship.MaxVigor,
                    Level = ship.Level,
                    Experience = ship.Experience,
                    Gold = ship.Gold,
                    Silver = ship.Silver,
                    ShipType = ship.Type,
                    IsInCombat = ship.IsInCombat,
                    IsDocked = ship.IsDocked,
                    IsSinking = ship.CurrentHull <= 0,
                    LastActivity = DateTime.UtcNow
                };

                await redisManager.SetAsync(shipDataKey, shipData, TimeSpan.FromMinutes(30));

                // Create player session
                var sessionData = new PlayerSessionDto()
                {
                    AccountId = request.AccountId,
                    PlayerId = ship.PlayerId,
                    ShipId = request.ShipId,
                    ConnectTime = DateTime.UtcNow,
                    ServerId = availableServer.Name,
                    ShipStats = shipStats
                };

                var sessionKey = RedisKeyManager.GetPlayerSessionKey(ship.PlayerId);
                await redisManager.SetAsync(sessionKey, sessionData, TimeSpan.FromHours(6));

                // Initialize player ammo system
                await activeCannonballManager.OnPlayerConnectedAsync(ship.PlayerId);

                sessionStopwatch.Stop();
                logger.LogInformation("🎯 [ID:{RequestId}] Session Setup: {SessionMs}ms", requestId,
                    sessionStopwatch.ElapsedMilliseconds);

                // ⚡ STEP 5: Update server player count
                availableServer.TryAddPlayer();
                await context.SaveChangesAsync();

                // Add to server player list in Redis
                var serverPlayersKey = RedisKeyManager.GetServerPlayersKey(availableServer.Name);
                var playerList = await redisManager.GetSetMembersAsync<Guid>(serverPlayersKey) ?? new List<Guid>();
                await redisManager.AddToSetAsync(serverPlayersKey, ship.PlayerId);

                totalStopwatch.Stop();

                var response = new ConnectionResponseDto
                {
                    Success = true,
                    ServerId = availableServer.Name,
                    ServerHost = availableServer.HostName,
                    ServerPort = availableServer.Port,
                    SessionId = sessionData.PlayerId.ToString(),
                    PlayerSession = sessionData,
                    ConnectionTime = totalStopwatch.ElapsedMilliseconds
                };

                logger.LogInformation(
                    "🚀 [ID:{RequestId}] CONNECTION SUCCESS | Total: {TotalMs}ms | Server: {ServerName} ({LoadPercentage:F1}% load)",
                    requestId, totalStopwatch.ElapsedMilliseconds, availableServer.Name,
                    availableServer.LoadPercentage);

                return Ok(ApiResponse<ConnectionResponseDto>.SuccessResult(response,
                    $"Connected to {availableServer.Name}"));
            }
            catch (Exception ex)
            {
                totalStopwatch.Stop();
                logger.LogError(ex, "❌ [ID:{RequestId}] CONNECTION ERROR in {TotalMs}ms", requestId,
                    totalStopwatch.ElapsedMilliseconds);
                return StatusCode(500, ApiResponse<ConnectionResponseDto>.ErrorResult("Connection failed"));
            }
        }

        /// <summary>
        /// Player disconnect - cleanup session
        /// </summary>
        [HttpPost("disconnect")]
        public async Task<ActionResult<ApiResponse<object>>> Disconnect([FromBody] DisconnectRequestDto request)
        {
            var requestId = Guid.NewGuid().ToString("N")[..8];
            logger.LogInformation("👋 DISCONNECT [ID:{RequestId}] Player: {PlayerId}", requestId, request.PlayerId);

            try
            {
                // Get session data
                var sessionKey = RedisKeyManager.GetPlayerSessionKey(request.PlayerId);
                var sessionData = await redisManager.GetAsync<PlayerSessionDto>(sessionKey);

                if (sessionData != null)
                {
                    // Find and update server
                    var server = await context.Servers.FirstOrDefaultAsync(s => s.Name == sessionData.ServerId);
                    if (server != null)
                    {
                        server.TryRemovePlayer();
                        await context.SaveChangesAsync();
                    }

                    // Remove from server player list
                    var serverPlayersKey = RedisKeyManager.GetServerPlayersKey(sessionData.ServerId);
                    await redisManager.RemoveFromSetAsync(serverPlayersKey, request.PlayerId);

                    // Cleanup player data
                    await activeCannonballManager.OnPlayerDisconnectedAsync(request.PlayerId);
                    await redisManager.DeleteAsync(sessionKey);

                    logger.LogInformation("✅ [ID:{RequestId}] Player disconnected from {ServerId}", requestId,
                        sessionData.ServerId);
                }

                return Ok(ApiResponse<object>.SuccessResult(null, "Disconnected successfully"));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ [ID:{RequestId}] DISCONNECT ERROR", requestId);
                return StatusCode(500, ApiResponse<object>.ErrorResult("Disconnect failed"));
            }
        }

        /// <summary>
        /// Server heartbeat - health check
        /// </summary>
        [HttpPost("heartbeat")]
        public async Task<ActionResult<ApiResponse<object>>> Heartbeat([FromBody] ServerHeartbeatDto heartbeat)
        {
            try
            {
                var server = await context.Servers.FirstOrDefaultAsync(s => s.Name == heartbeat.ServerId);
                if (server == null)
                {
                    return NotFound(ApiResponse<object>.ErrorResult("Server not found"));
                }

                server.UpdateHeartbeat(heartbeat.IsHealthy);
                server.UpdatePlayerCount(heartbeat.CurrentPlayers);

                await context.SaveChangesAsync();

                return Ok(ApiResponse<object>.SuccessResult(null, "Heartbeat received"));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Heartbeat error for server: {ServerId}", heartbeat.ServerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult("Heartbeat failed"));
            }
        }

        /// <summary>
        /// Get server status
        /// </summary>
        [HttpGet("servers")]
        public async Task<ActionResult<ApiResponse<List<ServerStatusDto>>>> GetServers()
        {
            try
            {
                var servers = await context.Servers
                    .Where(s => s.IsActive)
                    .ToListAsync();

                var serverStatusList = servers.Select(s => new ServerStatusDto
                {
                    Id = s.Id.ToString(),
                    Name = s.Name,
                    HostName = s.HostName,
                    Port = s.Port,
                    CurrentPlayers = s.CurrentPlayers,
                    MaxPlayers = s.MaxPlayers,
                    IsActive = s.IsActive,
                    IsHealthy = s.IsHealthy,
                    LastHeartbeat = s.LastHeartbeat,
                    Region = s.Region,
                    LoadPercentage = s.LoadPercentage,
                    IsOnline = s.IsOnline,
                    CanAcceptPlayers = s.CanAcceptPlayers
                }).ToList();

                return Ok(ApiResponse<List<ServerStatusDto>>.SuccessResult(serverStatusList, "Servers retrieved"));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Get servers error");
                return StatusCode(500, ApiResponse<List<ServerStatusDto>>.ErrorResult("Failed to get servers"));
            }
        }

        #region Private Methods

        /// <summary>
        /// Find best available server using load balancing
        /// </summary>
        private async Task<Server?> FindBestServerAsync(string? preferredRegion = null)
        {
            // Get all servers first, then filter in memory for computed properties
            var allServers = await context.Servers
                .Where(s => s.IsActive && s.IsHealthy && s.CurrentPlayers < s.MaxPlayers)
                .ToListAsync();

            // Filter by computed properties in memory
            var availableServers = allServers
                .Where(s => s is { CanAcceptPlayers: true })
                .ToList();

            if (availableServers.Count == 0)
            {
                return null;
            }

            // Prefer a regional server if specified
            if (string.IsNullOrEmpty(preferredRegion))
                return availableServers
                    .OrderBy(s => s.LoadPercentage)
                    .ThenBy(s => s.CurrentPlayers)
                    .FirstOrDefault();
            {
                var regionalServer = availableServers
                    .Where(s => s.Region == preferredRegion)
                    .OrderBy(s => s.LoadPercentage)
                    .FirstOrDefault();

                if (regionalServer != null)
                    return regionalServer;
            }

            // Fallback to best available server
            return availableServers
                .OrderBy(s => s.LoadPercentage)
                .ThenBy(s => s.CurrentPlayers)
                .FirstOrDefault();
        }

        #endregion
    }
}