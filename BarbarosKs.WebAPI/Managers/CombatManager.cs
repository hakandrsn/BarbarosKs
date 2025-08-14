using BarbarosKs.Shared.DTOs;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.WebAPI.Redis;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// MMO oyunu için gelişmiş savaş sistemi
    /// Real-time stats integration ile
    /// </summary>
    public class CombatManager(
        ILogger<CombatManager> logger,
        RedisManager redisManager,
        IServiceScopeFactory scopeFactory,
        ShipStatsManager statsManager,
        AmmoManager ammoManager)
    {
        #region Combat Actions

        /// <summary>
        /// Primary attack action - real-time stats ve ammo sistemi ile
        /// </summary>
        public async Task<CombatResult> ProcessPrimaryAttackAsync(Guid attackerShipId, Guid targetShipId)
        {
            var combatStopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                // ⚡ STEP 1: Get Attacker & Target Data (Redis-First)
                var attackerShipTask = GetShipCombatStateAsync(attackerShipId);
                var targetShipTask = GetShipCombatStateAsync(targetShipId);
                await Task.WhenAll(attackerShipTask, targetShipTask);
                var attackerShip = await attackerShipTask;
                var targetShip = await targetShipTask;

                if (attackerShip == null || targetShip == null)
                    return CombatResult.Failed("Attacker or Target not found in session.");

                // ⚡ STEP 2: Consume Ammunition (using the new AmmoManager)
                var ammoResult = await ammoManager.CheckAndConsumeAmmoAsync(attackerShipId);
                if (!ammoResult.IsSuccess)
                {
                    return CombatResult.Failed(ammoResult.Message);
                }

                var consumeData = ammoResult.ConsumeData!;
                // ⚡ STEP 3: Get Real-Time Stats for both ships
                var attackerStatsTask = statsManager.GetRealTimeStatsAsync(attackerShipId);
                var targetStatsTask = statsManager.GetRealTimeStatsAsync(targetShipId);
                await Task.WhenAll(attackerStatsTask, targetStatsTask);
                var attackerStats = await attackerStatsTask;
                var targetStats = await targetStatsTask;

                // ⚡ STEP 4: Calculate Damage
                var damageResult = CalculateDamage(attackerStats, targetStats, consumeData.CannonballBonuses);

                // ⚡ STEP 5: Apply Damage and Update Target in Redis
                if (damageResult.IsHit)
                {
                    targetShip.TakeDamage((int)damageResult.FinalDamage);
                    await UpdateShipInSessionAsync(targetShipId, targetShip);

                    _ = Task.Run(() => SyncShipHullToDatabase(targetShipId, targetShip.CurrentHull));
                }

                combatStopwatch.Stop();
                logger.LogInformation(
                    "⚔️ Combat Complete: {TotalMs}ms | {Attacker} → {Target} | Damage: {Damage} | Hit: {IsHit}",
                    combatStopwatch.ElapsedMilliseconds, attackerShipId, targetShipId, damageResult.FinalDamage,
                    damageResult.IsHit);

                return CombatResult.Success(damageResult);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Combat Error: Attacker={AttackerId}, Target={TargetId}", attackerShipId,
                    targetShipId);
                return CombatResult.Failed("Internal combat error.");
            }
        }


        private async Task<ShipCombatStateDto?> GetShipCombatStateAsync(Guid shipId)
        {
            // Sadece combat state (HP/Vigor/Ids) tutulur
            var shipStateKey = RedisKeyManager.GetShipCombatStateKey(shipId);
            var shipData = await redisManager.GetAsync<ShipCombatStateDto>(shipStateKey);

            if (shipData != null) return shipData;

            logger.LogWarning("⚠️ Redis Miss - Fallback to DB for Ship Combat State: {ShipId}", shipId);
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
            var shipFromDb = await context.Ships.FindAsync(shipId);

            if (shipFromDb == null) return null;

            shipData = new ShipCombatStateDto
            {
                ShipId = shipFromDb.Id,
                PlayerId = shipFromDb.PlayerId,
                CurrentHull = shipFromDb.CurrentHull,
                MaxHull = shipFromDb.MaxHull,
                CurrentVigor = shipFromDb.CurrentVigor,
                MaxVigor = shipFromDb.MaxVigor,
                IsInCombat = shipFromDb.IsInCombat,
                LastActivity = DateTime.UtcNow
            };
            await redisManager.SetAsync(shipStateKey, shipData, TimeSpan.FromMinutes(30));
            return shipData;
        }

        private async Task UpdateShipCombatStateAsync(Guid shipId, ShipCombatStateDto shipData)
        {
            var shipStateKey = RedisKeyManager.GetShipCombatStateKey(shipId);
            await redisManager.SetAsync(shipStateKey, shipData, TimeSpan.FromMinutes(30));
        }

        /// <summary>
        /// Special ability attack
        /// </summary>
        // public async Task<CombatResult> ProcessSpecialAbilityAsync(Guid shipId, string abilityType,
        //     Guid? targetShipId = null)
        // {
        //     try
        //     {
        //         var ship = await GetShipFromSessionAsync(shipId);
        //
        //         if (ship == null)
        //         {
        //             return CombatResult.Failed("Ship not found");
        //         }
        //
        //         var stats = await statsManager.GetRealTimeStatsAsync(shipId);
        //
        //         return abilityType.ToLower() switch
        //         {
        //             "heal" => await ProcessHealAbilityAsync(ship, stats),
        //             "rage" => await ProcessRageAbilityAsync(ship, stats),
        //             "shield" => await ProcessShieldAbilityAsync(ship, stats),
        //             // "aoe" => targetShipId.HasValue
        //             //     ? await ProcessAOEAttackAsync(ship, targetShipId.Value, stats)
        //             //     : CombatResult.Failed("Target required for AOE"),
        //             // _ => CombatResult.Failed("Unknown ability type")
        //         };
        //     }
        //     catch (Exception ex)
        //     {
        //         logger.LogError(ex, "Error processing special ability");
        //         return CombatResult.Failed("Internal error");
        //     }
        // }

        #endregion

        #region Damage Calculation

        /// <summary>
        /// Damage hesaplama - real-time stats ile
        /// </summary>
        private DamageCalculation CalculateDamage(ShipStatsDto attackerStats, ShipStatsDto targetStats,
            CannonballBonuses cannonballBonuses)
        {
            // Hit chance calculation
            var hitChance =
                Math.Clamp(attackerStats.HitRate + cannonballBonuses.AccuracyBonus - (targetStats.Speed * 0.1f), 5f,
                    95f);
            if (Random.Shared.NextSingle() * 100f > hitChance)
                return new DamageCalculation { IsHit = false };

            // Base damage = Gemi gücü + Gülle hasarı
            var baseDamage = attackerStats.AttackPower + cannonballBonuses.DamageBonus;

            // Critical hit calculation
            var critChance = attackerStats.CriticalHitChance + cannonballBonuses.CriticalChanceBonus;
            var isCritical = Random.Shared.NextSingle() * 100f <= critChance;

            if (isCritical)
            {
                // Gemi kritik çarpanı + Gülle kritik çarpan bonusu
                var totalCritMultiplier =
                    attackerStats.CriticalHitMultiplier + cannonballBonuses.CriticalMultiplierBonus;
                baseDamage *= totalCritMultiplier;
            }

            // +/- 20% hasar aralığı
            var varianceMultiplier = 1f + (Random.Shared.NextSingle() * 0.4f - 0.2f);
            var damageWithVariance = baseDamage * varianceMultiplier;

            // Apply armor reduction
            var armorReduction = targetStats.Armor / (targetStats.Armor + 100f);
            var finalDamage = damageWithVariance * (1f - armorReduction);

            return new DamageCalculation
            {
                FinalDamage = Math.Max(1, finalDamage),
                IsCritical = isCritical,
                IsHit = true,
            };
        }

        private async Task<ShipCombatStateDto?> GetShipFromSessionAsync(Guid shipId)
        {
            var shipDataKey = RedisKeyManager.GetShipCombatStateKey(shipId);
            var shipData = await redisManager.GetAsync<ShipCombatStateDto>(shipDataKey);

            if (shipData != null) return shipData;

            logger.LogWarning("⚠️ Redis Miss - Fallback to DB for Ship: {ShipId}", shipId);
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
            var shipFromDb = await context.Ships.FindAsync(shipId);

            if (shipFromDb == null) return null;

            shipData = new ShipCombatStateDto
            {
                ShipId = shipFromDb.Id,
                PlayerId = shipFromDb.PlayerId,
                CurrentHull = shipFromDb.CurrentHull,
                MaxHull = shipFromDb.MaxHull,
                CurrentVigor = shipFromDb.CurrentVigor,
                MaxVigor = shipFromDb.MaxVigor,
                IsInCombat = shipFromDb.IsInCombat,
                LastActivity = DateTime.UtcNow
            };
            await redisManager.SetAsync(shipDataKey, shipData, TimeSpan.FromMinutes(30));
            return shipData;
        }

        private async Task UpdateShipInSessionAsync(Guid shipId, ShipCombatStateDto shipData)
        {
            var shipDataKey = RedisKeyManager.GetShipCombatStateKey(shipId);
            await redisManager.SetAsync(shipDataKey, shipData, TimeSpan.FromMinutes(30));
        }

        private async Task SyncShipHullToDatabase(Guid shipId, int currentHull)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
                // Using ExecuteSqlAsync for a targeted, fast update without loading the entity.
                await context.Database.ExecuteSqlAsync(
                    $"UPDATE \"Ships\" SET \"CurrentHull\" = {currentHull}, \"UpdatedAt\" = {DateTime.UtcNow} WHERE \"Id\" = {shipId}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Failed to sync ship hull to DB for Ship: {ShipId}", shipId);
            }
        }

        #endregion

        #region Special Abilities

        /// <summary>
        /// Heal ability
        /// </summary>
        // private async Task<CombatResult> ProcessHealAbilityAsync(ShipData ship, ShipStatsDto stats)
        // {
        //     var healAmount = (int)(stats.HealingPower * 1.5f);
        //
        //     // Update ship in Redis
        //     await UpdateShipInSessionAsync(ship.ShipId, ship);
        //
        //     // await BroadcastCombatEventAsync(new CombatEvent
        //     // {
        //     //     EventType = "Heal",
        //     //     AttackerShipId = ship.ShipId,
        //     //     TargetShipId = ship.ShipId,
        //     //     Damage = -healAmount, // Negative for healing
        //     //     Timestamp = DateTime.UtcNow
        //     // });
        //
        //     return CombatResult.Success(new DamageCalculation { FinalDamage = healAmount });
        // }

        /// <summary>
        /// Rage ability - damage boost
        /// </summary>
        // private async Task<CombatResult> ProcessRageAbilityAsync(ShipData ship, ShipStatsDto stats)
        // {
        //     // Apply temporary buff (would need buff system)
        //
        //     // Update ship in Redis
        //     await UpdateShipInSessionAsync(ship.ShipId, ship);
        //
        //     // await BroadcastCombatEventAsync(new CombatEvent
        //     // {
        //     //     EventType = "Rage",
        //     //     AttackerShipId = ship.ShipId,
        //     //     TargetShipId = ship.ShipId,
        //     //     Timestamp = DateTime.UtcNow
        //     // });
        //
        //     return CombatResult.Success();
        // }
        //
        // /// <summary>
        // /// Shield ability - damage reduction
        // /// </summary>
        // private async Task<CombatResult> ProcessShieldAbilityAsync(ShipData ship, ShipStatsDto stats)
        // {
        //     // Apply temporary shield (would need buff system)
        //
        //     // Update ship in Redis
        //     await UpdateShipInSessionAsync(ship.ShipId, ship);
        //
        //     // await BroadcastCombatEventAsync(new CombatEvent
        //     // {
        //     //     EventType = "Shield",
        //     //     AttackerShipId = ship.ShipId,
        //     //     TargetShipId = ship.ShipId,
        //     //     Timestamp = DateTime.UtcNow
        //     // });
        //
        //     return CombatResult.Success();
        // }

        #endregion
    }
}