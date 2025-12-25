using BarbarosKs.Shared.DTOs;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Domain.Entities;
using BarbarosKs.WebAPI.Redis;
using BarbarosKs.WebAPI.Managers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using BarbarosKs.WebAPI.Metrics;
using Microsoft.AspNetCore.Authorization;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2DTOs;
using BarbarosKs.Shared.V2Enums;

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
        RedisManager redisManager, // Direkt RedisManager'a da ihtiyacımız var.
        AmmoManager ammoManager,
        SessionManager sessionManager) : ControllerBase
    {
        [HttpPost("request")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<ConnectionResponseDto>>> RequestConnection(
            [FromBody] ConnectionRequestDto request)
        {
            var totalStopwatch = Stopwatch.StartNew();
            var accountId = GetAccountIdFromToken();
            if (accountId == null)
            {
                // [Authorize] attribute'ü bunu zaten engeller, ancak ek bir güvenlik katmanıdır.
                return Unauthorized(
                    ApiResponse<List<PlayerShipListDto>>.ErrorResult("Bağlantı şeklinizden hoşnut değiliz."));
            }

            try
            {
                var ship = await context.Ships
                    .AsNoTracking()
                    .Include(s => s.Player)
                    .Include(c => c.Inventory) // Unified Inventory
                    .FirstOrDefaultAsync(s => s.Id == request.ShipId && s.Player.AccountId == accountId.Value);

                if (ship == null)
                {
                    return BadRequest(
                        ApiResponse<ConnectionResponseDto>.ErrorResult("Ship not found or not owned by account"));
                }

                var availableServer = await FindBestServerAsync(request.PreferredRegion);
                if (availableServer == null)
                {
                    ConnectionMetrics.ConnectionErrors.Add(1);
                    return StatusCode(503, ApiResponse<ConnectionResponseDto>.ErrorResult("No servers available"));
                }

                // ⚡ ADIM 1: ÖNCE ESKİ OTURUMU VE VERİLERİ TEMİZLE (varsa)
                var oldSession =
                    await redisManager.GetAsync<PlayerSessionDto>(RedisKeyManager.GetPlayerSessionKey(ship.PlayerId));
                if (oldSession != null)
                {
                    logger.LogInformation(
                        "Player {PlayerId} is switching ships or re-connecting. Cleaning up old session data for Ship {OldShipId}.",
                        ship.PlayerId, oldSession.ShipId);
                    await sessionManager.EndSessionAsync(ship.PlayerId);
                }

                // ⚡ ADIM 2: YENİ GEMİ İÇİN VERİLERİ OLUŞTUR
                // ShipData (position/rotation/state) - Redis-first, fallback DB
                var shipStateKey = RedisKeyManager.GetShipStateKey(ship.Id);
                var shipData = await redisManager.GetAsync<ShipData>(shipStateKey);
                if (shipData == null)
                {
                    shipData = new ShipData
                    {
                        ShipName = ship.Name,
                        Level = ship.Level,
                        Experience = ship.Experience,
                        Gold = ship.Gold,
                        Silver = ship.Silver,
                        ShipType = ship.Type,
                        IsDocked = ship.IsDocked,
                        IsSinking = ship.IsSinking,
                        LastActivity = DateTime.UtcNow,
                        PositionX = ship.PositionX,
                        PositionY = ship.PositionY,
                        PositionZ = ship.PositionZ,
                        RotationX = ship.RotationX,
                        RotationY = ship.RotationY,
                        RotationZ = ship.RotationZ,
                        RotationW = ship.RotationW,
                        ActiveCannonballCode = ship.ActiveCannonballCode,
                        Cannonballs = ship.Inventory
                           .Where(i => i.Location == ItemLocation.AmmoSlot && i.Quantity > 0) 
                           .Select(i => new InventoryDto
                           {
                               ItemCode = i.ItemCode,
                               Quantity = i.Quantity,
                               Item = i.Item != null ? new ItemDto 
                               { 
                                   Code = i.Item.Code, 
                                   Name = i.Item.Name 
                               } : null
                           }).ToList()
                    };
                    await redisManager.SetAsync(shipStateKey, shipData, TimeSpan.FromHours(24));
                }

                await ammoManager.InitializeShipAmmoAsync(ship.Id);

                // ⚡ ADIM 3: YENİ OTURUMU OLUŞTUR
                var sessionData = await sessionManager.CreateSessionAsync(
                    accountId.Value, ship.PlayerId, ship.Id, availableServer.Name,
                    HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

                // ⚡ ADIM 4: VERİTABANINI GÜNCELLE
                await context.Servers
                    .Where(s => s.Id == availableServer.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(b => b.CurrentPlayers, b => b.CurrentPlayers + 1));

                var response = new ConnectionResponseDto
                {
                    Success = true,
                    ServerId = availableServer.Name,
                    ServerHost = availableServer.HostName,
                    ServerPort = availableServer.Port,
                    SessionId = sessionData.PlayerId.ToString(),
                    PlayerSession = sessionData,
                    ShipData = shipData,
                    ShipStats = null,
                    ConnectionTime = totalStopwatch.ElapsedMilliseconds
                };

                ConnectionMetrics.ActiveConnections.Add(1);
                return Ok(ApiResponse<ConnectionResponseDto>.SuccessResult(response,
                    $"Connected to {availableServer.Name}"));
            }
            catch (Exception ex)
            {
                ConnectionMetrics.ConnectionErrors.Add(1);
                logger.LogError(ex, "❌ CONNECTION ERROR for Account: {AccountId}", accountId.Value);
                return StatusCode(500,
                    ApiResponse<ConnectionResponseDto>.ErrorResult("Connection failed due to an internal error."));
            }
            finally
            {
                ConnectionMetrics.ConnectionRequestDuration.Record(totalStopwatch.Elapsed.TotalSeconds);
            }
        }

        [HttpPost("disconnect")]
        public async Task<ActionResult<ApiResponse<object>>> Disconnect([FromBody] DisconnectRequestDto request)
        {
            try
            {
                var serverId = await sessionManager.EndSessionAsync(request.PlayerId);

                if (!string.IsNullOrEmpty(serverId))
                {
                    await context.Servers
                        .Where(s => s.Name == serverId && s.CurrentPlayers > 0)
                        .ExecuteUpdateAsync(s => s.SetProperty(b => b.CurrentPlayers, b => b.CurrentPlayers - 1));
                }

                ConnectionMetrics.ActiveConnections.Add(-1);
                return Ok(ApiResponse<object>.SuccessResult(null, "Disconnected successfully"));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ DISCONNECT ERROR for Player {PlayerId}", request.PlayerId);
                return StatusCode(500, ApiResponse<object>.ErrorResult("Disconnect failed."));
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

        private Guid? GetAccountIdFromToken()
        {
            var accountIdClaim = User.FindFirst("uid")?.Value;
            return Guid.TryParse(accountIdClaim, out var accountId) ? accountId : null;
        }

        #endregion
    }
}