using System.Numerics;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Extensions;
using BarbarosKs.GameServer.Handlers.Messaging;
using BarbarosKs.GameServer.Handlers.Validation;
using BarbarosKs.Shared.DTOs;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer.Handlers.Actions
{
    /// <summary>
    /// Attack action'larını handle eden strategy implementation
    /// Validation chain'ini kullanır ve projectile spawn'lar
    /// </summary>
    public class AttackActionHandler(
        ILogger<AttackActionHandler> logger,
        IServiceScopeFactory scopeFactory,
        IMessageBroadcaster messageBroadcaster,
        IValidationHandler validationChain)
        : IActionHandler
    {
        public bool CanHandle(string actionType)
        {
            return actionType.ToLower() is "attack" or "primaryattack";
        }

        public async Task<bool> HandleAsync(GameClient client, C2S_PlayerActionData actionData, CancellationToken cancellationToken = default)
        {
            if (!client.PlayerId.HasValue || !client.ActiveShipId.HasValue)
            {
                logger.LogWarning("❌ [ATTACK] Client missing player/ship info: ClientId={ClientId}", client.Id);
                await client.SendError(actionData.ActionType, "Player bilgisi eksik");
                return false;
            }

            logger.LogInformation("⚔️ [ATTACK] Processing attack: PlayerId={PlayerId}, ActionType={ActionType}", 
                client.PlayerId, actionData.ActionType);

            try
            {
                // 1. Player stats'ları al
                using var scope = scopeFactory.CreateScope();
                var playerStatsService = scope.ServiceProvider.GetRequiredService<IPlayerStatsService>();
                
                var playerStats = await playerStatsService.GetCachedPlayerStats(client.PlayerId.Value, client.ActiveShipId.Value);
                if (playerStats == null)
                {
                    logger.LogInformation("🔄 [ATTACK] Stats cache miss, calculating: PlayerId={PlayerId}", client.PlayerId);
                    playerStats = await playerStatsService.CalculateAndCachePlayerStats(client.PlayerId.Value, client.ActiveShipId.Value);
                }

                // 2. Validation chain'ini çalıştır
                var validationResult = await validationChain.ValidateAsync(client, actionData, playerStats);
                if (!validationResult.IsValid)
                {
                    logger.LogWarning("❌ [ATTACK] Validation failed: PlayerId={PlayerId}, Error={Error}", 
                        client.PlayerId, validationResult.ErrorMessage);
                    
                    await client.SendActionResult(actionData.ActionType, false, 
                        validationResult.ErrorCode ?? ActionResultCode.ValidationFailed, 
                        validationResult.ErrorMessage ?? "Geçersiz saldırı");
                    return false;
                }

                // 3. Gülle tüketimi yap
                var cannonballService = scope.ServiceProvider.GetRequiredService<ICannonballService>();
                var cannonballConsumed = await cannonballService.ConsumeCannonballAsync(playerStats.ShipId);
                
                if (!cannonballConsumed)
                {
                    logger.LogWarning("❌ [ATTACK] Cannonball consumption failed: ShipId={ShipId}", playerStats.ShipId);
                    await client.SendActionResult(actionData.ActionType, false, ActionResultCode.InsufficientAmmo, "Gülle tüketilemedi!");
                    return false;
                }

                // 4. Attack timing'i kaydet
                client.SetLastActionTime("attack", DateTime.UtcNow);

                // 5. Başarılı attack mesajı gönder
                await client.SendActionResult(actionData.ActionType, true, ActionResultCode.Success, 
                    $"Saldırı başarılı! ({playerStats.ActiveCannonballTypeName})");

                // 6. Projectile spawn mesajını tüm client'lara broadcast et
                await BroadcastProjectileSpawn(client, actionData, playerStats);

                logger.LogInformation("✅ [ATTACK] Attack completed: PlayerId={PlayerId}, Damage={Damage}, ProjectileType={ProjectileType}", 
                    client.PlayerId, playerStats.TotalDamageWithCannonball, playerStats.ActiveCannonballTypeName);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ [ATTACK] Attack processing error: PlayerId={PlayerId}", client.PlayerId);
                await client.SendError(actionData.ActionType, "Sunucu hatası");
                return false;
            }
        }

        private async Task BroadcastProjectileSpawn(GameClient client, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto playerStats)
        {
            var projectileData = new S2C_ProjectileSpawnData
            {
                ProjectileId = Guid.NewGuid(),
                CannonballCode = playerStats.ActiveCannonballCode,
                ProjectileType = playerStats.ActiveCannonballTypeName,
                ShooterId = client.PlayerId.Value,
                TargetId = actionData.TargetId,
                Damage = (int)playerStats.TotalDamageWithCannonball,
                FlightTime = CalculateProjectileFlightTime(actionData.SourcePosition, actionData.TargetPosition),
                PrefabPath = playerStats.ProjectilePrefabPath,
                SourcePosition = actionData.SourcePosition,
                TargetPosition = actionData.TargetPosition,
                IconPath = playerStats.CannonballIconPath
            };

            await messageBroadcaster.BroadcastToAllAsync(MessageType.S2C_ProjectileSpawn, projectileData);
            
            logger.LogDebug("🚀 [ATTACK] Projectile spawned: ProjectileId={ProjectileId}, Type={Type}", 
                projectileData.ProjectileId, projectileData.ProjectileType);
        }

        private static float CalculateProjectileFlightTime(Vector3 source, Vector3 target)
        {
            var distance = Vector3.Distance(source, target);
            const float projectileSpeed = 50f; // Base projectile speed
            return distance / projectileSpeed;
        }
    }
} 