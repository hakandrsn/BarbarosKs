using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Redis;
using Microsoft.EntityFrameworkCore;
using System.Numerics;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// Spawn/Respawn işlemlerini yöneten manager.
    /// DB ve Redis senkronizasyonunu garanti eder.
    /// </summary>
    public class SpawnManager(
        ILogger<SpawnManager> logger,
        RedisManager redisManager,
        IServiceScopeFactory scopeFactory)
    {
        private readonly ILogger<SpawnManager> _logger = logger;
        private readonly RedisManager _redis = redisManager;
        private readonly IServiceScopeFactory _scopeFactory = scopeFactory;

        public async Task<ShipRespawnResultDto?> RespawnShipAsync(Guid accountId, Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Player)
                    .FirstOrDefaultAsync(s => s.Id == shipId && s.Player.AccountId == accountId);

                if (ship == null)
                {
                    _logger.LogWarning("Respawn failed: Ship not found or not owned. AccountId={AccountId}, ShipId={ShipId}", accountId, shipId);
                    return null;
                }

                // Transform & health reset
                ship.UpdateTransform(Vector3.Zero, Quaternion.Identity);
                ship.SetCurrentHull(ship.MaxHull);

                await context.SaveChangesAsync();

                // Update Redis: Ship state (spawn/init)
                var stateKey = RedisKeyManager.GetShipStateKey(shipId);
                var state = await _redis.GetAsync<ShipData>(stateKey) ?? new ShipData
                {
                    Level = ship.Level,
                    Experience = ship.Experience,
                    Gold = ship.Gold,
                    Silver = ship.Silver,
                    ShipType = ship.Type,
                    IsDocked = ship.IsDocked
                };
                state.PositionX = 0;
                state.PositionY = 0;
                state.PositionZ = 0;
                state.RotationX = 0;
                state.RotationY = 0;
                state.RotationZ = 0;
                state.RotationW = 1;
                state.IsSinking = false;
                state.LastActivity = DateTime.UtcNow;
                await _redis.SetAsync(stateKey, state, TimeSpan.FromHours(24));

                // Update Redis: Combat state (HP/Vigor)
                var combatKey = RedisKeyManager.GetShipCombatStateKey(shipId);
                var combat = await _redis.GetAsync<ShipCombatStateDto>(combatKey) ?? new ShipCombatStateDto
                {
                    ShipId = shipId,
                    PlayerId = ship.PlayerId,
                    MaxVigor = ship.MaxVigor,
                    CurrentVigor = ship.MaxVigor,
                    IsInCombat = false
                };
                combat.MaxHull = ship.MaxHull;
                combat.CurrentHull = ship.MaxHull;
                combat.LastActivity = DateTime.UtcNow;
                await _redis.SetAsync(combatKey, combat, TimeSpan.FromMinutes(30));

                return new ShipRespawnResultDto
                {
                    ShipId = ship.Id,
                    PlayerId = ship.PlayerId,
                    PositionX = 0,
                    PositionY = 0,
                    PositionZ = 0,
                    RotationX = 0,
                    RotationY = 0,
                    RotationZ = 0,
                    RotationW = 1,
                    CurrentHull = ship.MaxHull,
                    MaxHull = ship.MaxHull,
                    CurrentVigor = ship.MaxVigor,
                    MaxVigor = ship.MaxVigor,
                    RespawnedAt = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Respawn error. AccountId={AccountId}, ShipId={ShipId}", accountId, shipId);
                return null;
            }
        }
    }
}


