using BarbarosKs.Application.Interfaces;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Extensions;
using BarbarosKs.GameServer.Handlers.Messaging;
using BarbarosKs.GameServer.World;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer.Handlers.Actions
{
    /// <summary>
    /// Join game isteklerini handle eden specialized handler
    /// Authentication, player verification ve world state management
    /// </summary>
    public class JoinGameActionHandler
    {
        private readonly ILogger<JoinGameActionHandler> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMessageBroadcaster _messageBroadcaster;
        private readonly GameWorld _gameWorld;

        public JoinGameActionHandler(
            ILogger<JoinGameActionHandler> logger,
            IServiceScopeFactory scopeFactory,
            IMessageBroadcaster messageBroadcaster,
            GameWorld gameWorld)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
            _messageBroadcaster = messageBroadcaster;
            _gameWorld = gameWorld;
        }

        public async Task<bool> HandleJoinGameAsync(GameClient client, GameMessage message)
        {
            _logger.LogInformation("🟡 [JOIN] Join request received from client {ClientId}", client.Id);
            _logger.LogInformation("🔍 [JOIN] Message DataJson: {DataJson}", message.DataJson);

            using var scope = _scopeFactory.CreateScope();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
            var dbContext = scope.ServiceProvider.GetRequiredService<GameDbContext>();

            var joinData = JsonConvert.DeserializeObject<C2S_JoinGameData>(message.DataJson);
            if (joinData == null)
            {
                _logger.LogError("❌ [JOIN] Join data deserialization failed for client {ClientId}", client.Id);
                return false;
            }

            _logger.LogInformation("✅ [JOIN] Join data received. ShipId: {ShipId}, Token length: {TokenLength}",
                joinData.SelectedShipId, joinData.AuthToken?.Length ?? 0);

            // 1. Token validation
            _logger.LogInformation("🔍 [JOIN] Validating JWT token...");
            var accountId = tokenService.ValidateJwtToken(joinData.AuthToken);
            if (accountId == null)
            {
                _logger.LogWarning("❌ [JOIN] Invalid join token from client {ClientId}. Token: {Token}",
                    client.Id, joinData.AuthToken?.Substring(0, Math.Min(50, joinData.AuthToken?.Length ?? 0)));
                return false;
            }

            _logger.LogInformation("✅ [JOIN] Token validation successful. AccountId: {AccountId}", accountId);

            // 2. Player lookup
            _logger.LogInformation("🔍 [JOIN] Looking up player for AccountId: {AccountId}", accountId);
            var player = await dbContext.Players.FirstOrDefaultAsync(p => p.AccountId == accountId.Value);
            if (player == null)
            {
                _logger.LogWarning("❌ [JOIN] Player not found for AccountId: {AccountId}", accountId);
                return false;
            }

            _logger.LogInformation("✅ [JOIN] Player found. PlayerId: {PlayerId}", player.Id);

            // 3. Ship verification
            _logger.LogInformation("🔍 [JOIN] Looking up ship. ShipId: {ShipId}, PlayerId: {PlayerId}", joinData.SelectedShipId, player.Id);
            var ship = await dbContext.Ships.Include(s => s.Player).FirstOrDefaultAsync(s => s.Id == joinData.SelectedShipId && s.PlayerId == player.Id);

            if (ship == null)
            {
                _logger.LogWarning("❌ [JOIN] Player {PlayerId} tried to join with a ship they don't own: {ShipId}",
                    player.Id, joinData.SelectedShipId);
                return false;
            }

            _logger.LogInformation("✅ [JOIN] Ship found and ownership verified. ShipId: {ShipId}", ship.Id);

            // 4. Client authentication
            client.IsAuthenticated = true;
            client.PlayerId = player?.Id;
            client.ActiveShipId = ship.Id;

            // 5. Add ship to world
            _logger.LogInformation("🔍 [JOIN] Adding ship to game world...");
            await _gameWorld.AddShipToWorldAsync(ship);

            if (player != null)
            {
                _logger.LogInformation("✅ [JOIN] Player authenticated and ship added to world. PlayerId: {PlayerId}, ShipId: {ShipId}", player.Id, ship.Id);

                // 6. Send world state to new player
                await SendWorldStateToPlayer(client, player, ship);

                // 7. Broadcast entity spawn to other players
                await BroadcastEntitySpawn(client, player, ship);

                _logger.LogInformation("🟢 [JOIN] Join request completed successfully for client {ClientId}", client.Id);
                return true;
            }

            return false;
        }

        private async Task SendWorldStateToPlayer(GameClient client, BarbarosKs.Domain.Entities.Player player, BarbarosKs.Domain.Entities.Ship ship)
        {
            _logger.LogInformation("🔍 [JOIN] Getting world state...");
            var worldStateData = _gameWorld.GetWorldState(player.Id, ship.Id);
            _logger.LogInformation("✅ [JOIN] World state obtained. Entity count: {EntityCount}", worldStateData.Entities.Count);

            var worldStateMessage = new GameMessage
            {
                Type = MessageType.S2C_WorldState,
                DataJson = JsonConvert.SerializeObject(worldStateData)
            };

            _logger.LogInformation("🔍 [JOIN] Sending world state to client {ClientId}...", client.Id);
            await _messageBroadcaster.SendMessageToClientAsync(client.Id, worldStateMessage);
            _logger.LogInformation("✅ [JOIN] World state sent to client {ClientId}. Entity count: {EntityCount}",
                client.Id, worldStateData.Entities.Count);
        }

        private async Task BroadcastEntitySpawn(GameClient client, BarbarosKs.Domain.Entities.Player player, BarbarosKs.Domain.Entities.Ship ship)
        {
            _logger.LogInformation("🔍 [JOIN] Broadcasting entity spawn to other players...");
            var worldStateData = _gameWorld.GetWorldState(player.Id, ship.Id);
            var spawnData = new S2C_EntitySpawnData
            {
                Entity = worldStateData.Entities.First(e => e.EntityId == ship.Id.ToString())
            };
            var spawnMessage = new GameMessage
            {
                Type = MessageType.S2C_EntitySpawn,
                DataJson = JsonConvert.SerializeObject(spawnData)
            };
            await _messageBroadcaster.BroadcastMessageAsync(spawnMessage, client.Id);

            _logger.LogInformation("✅ [JOIN] Entity spawn message broadcasted for ship {ShipId}", ship.Id);
        }
    }
} 