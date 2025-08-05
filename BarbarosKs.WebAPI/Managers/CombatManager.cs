using System.Collections.Concurrent;
using System.Text.Json;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs.stats;
using BarbarosKs.WebAPI.World;
using StackExchange.Redis;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// MMO oyunu için gelişmiş savaş sistemi
    /// Real-time stats integration ile
    /// </summary>
    public class CombatManager
    {
        private readonly ILogger<CombatManager> _logger;
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _database;
        private readonly ISubscriber _subscriber;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ShipStatsManager _statsManager;
        private readonly ActiveCannonballManager _activeCannonballManager;
        private AmmoManager? _ammoManager;

        // Combat tracking
        private readonly ConcurrentDictionary<Guid, CombatState> _combatStates = new();
        private readonly ConcurrentDictionary<Guid, DateTime> _lastAttackTime = new();
        private readonly ConcurrentDictionary<Guid, List<DamageEvent>> _recentDamage = new();

        // Combat configuration
        // Range kontrolü Unity Server'da yapılıyor - BASE_ATTACK_RANGE artık gerekmiyor
        private const float CRITICAL_HIT_MULTIPLIER = 2.0f;
        private const int DAMAGE_HISTORY_SECONDS = 10;

        // Redis channels
        private const string COMBAT_EVENT_CHANNEL = "combat:events";
        private const string DAMAGE_EVENT_CHANNEL = "damage:events";

        public CombatManager(
            ILogger<CombatManager> logger,
            IConnectionMultiplexer redis,
            IServiceScopeFactory scopeFactory,
            ShipStatsManager statsManager,
            ActiveCannonballManager activeCannonballManager)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _redis = redis ?? throw new ArgumentNullException(nameof(redis));
            _database = _redis.GetDatabase();
            _subscriber = _redis.GetSubscriber();
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _statsManager = statsManager ?? throw new ArgumentNullException(nameof(statsManager));
            _activeCannonballManager = activeCannonballManager ?? throw new ArgumentNullException(nameof(activeCannonballManager));

            InitializeCombatSubscriptions();
        }

        /// <summary>
        /// Manager'ları inject eder (circular dependency'yi önlemek için)
        /// </summary>
        public void InjectManagers(AmmoManager ammoManager)
        {
            _ammoManager = ammoManager;
        }

        #region Combat Actions

        /// <summary>
        /// Primary attack action - real-time stats ve ammo sistemi ile
        /// </summary>
        public async Task<CombatResult> ProcessPrimaryAttackAsync(Guid attackerShipId, Guid targetShipId)
        {
            var combatStopwatch = System.Diagnostics.Stopwatch.StartNew();
            var stepStopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            try
            {
                // ⚡ STEP 1: Ship Data Loading (Redis First!)
                stepStopwatch.Restart();
                var attackerShip = await GetShipFromSessionAsync(attackerShipId);
                var targetShip = await GetShipFromSessionAsync(targetShipId);
                stepStopwatch.Stop();
                
                _logger.LogInformation("📦 Ship Data Load: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);

                if (attackerShip == null || targetShip == null)
                {
                    _logger.LogWarning("Ship not found in session. Attacker: {AttackerId}, Target: {TargetId}",
                        attackerShipId, targetShipId);
                    return CombatResult.Failed("Ship not found in session");
                }

                // ⚡ STEP 2: Ammo Check (Redis)
                stepStopwatch.Restart();
                var ammoCheckResult = await CheckAndConsumeActiveCannonballAsync(attackerShip.PlayerId);
                stepStopwatch.Stop();
                
                _logger.LogInformation("🎯 Ammo Check: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);
                
                if (!ammoCheckResult.success)
                {
                    _logger.LogWarning("Redis ammo check failed: {Message}, AttackerId: {AttackerShipId}, PlayerId: {PlayerId}",
                        ammoCheckResult.message, attackerShipId, attackerShip.PlayerId);
                    return CombatResult.Failed(ammoCheckResult.message);
                }

                // ⚡ STEP 3: Stats Retrieval (Redis)
                stepStopwatch.Restart();
                var attackerStats = await _statsManager.GetRealTimeStatsAsync(attackerShipId);
                var targetStats = await _statsManager.GetRealTimeStatsAsync(targetShipId);
                stepStopwatch.Stop();
                
                _logger.LogInformation("📊 Stats Retrieval: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);

                // ⚡ STEP 4: Combat State
                stepStopwatch.Restart();
                await EnterCombatAsync(attackerShipId, targetShipId);
                stepStopwatch.Stop();
                
                _logger.LogInformation("⚔️ Combat State: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);

                // ⚡ STEP 5: Damage Calculation
                stepStopwatch.Restart();
                var damageResult = CalculateDamage(attackerStats, targetStats);
                stepStopwatch.Stop();
                
                _logger.LogInformation("🎯 Damage Calc: {StepMs}ms (Damage: {Damage}, Critical: {IsCritical})", 
                    stepStopwatch.ElapsedMilliseconds, damageResult.FinalDamage, damageResult.IsCritical);

                // ⚡ STEP 6: Apply Damage & Update Redis
                stepStopwatch.Restart();
                targetShip.TakeDamage((int)damageResult.FinalDamage);
                await UpdateShipInSessionAsync(targetShipId, targetShip);
                stepStopwatch.Stop();
                
                _logger.LogInformation("💾 Ship Update: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);

                // ⚡ STEP 7: Event Processing
                stepStopwatch.Restart();
                
                var damageEvent = new DamageEvent
                {
                    AttackerShipId = attackerShipId,
                    TargetShipId = targetShipId,
                    Damage = damageResult.FinalDamage,
                    IsCritical = damageResult.IsCritical,
                    DamageType = "Primary",
                    Timestamp = DateTime.UtcNow
                };

                await RecordDamageEventAsync(damageEvent);
                _lastAttackTime[attackerShipId] = DateTime.UtcNow;

                await BroadcastCombatEventAsync(new CombatEvent
                {
                    EventType = "Attack",
                    AttackerShipId = attackerShipId,
                    TargetShipId = targetShipId,
                    Damage = damageResult.FinalDamage,
                    IsCritical = damageResult.IsCritical,
                    Timestamp = DateTime.UtcNow
                });
                
                stepStopwatch.Stop();
                _logger.LogInformation("📡 Event Processing: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);

                // ☠️ Ship destroyed check
                if (targetShip.IsSinking)
                {
                    stepStopwatch.Restart();
                    await HandleShipDestroyedAsync(attackerShipId, targetShipId);
                    stepStopwatch.Stop();
                    _logger.LogInformation("☠️ Ship Destroyed: {StepMs}ms", stepStopwatch.ElapsedMilliseconds);
                }

                combatStopwatch.Stop();
                
                _logger.LogInformation(
                    "⚔️ Combat Complete: {TotalMs}ms | {Attacker} → {Target} | Damage: {Damage} | Critical: {IsCritical}",
                    combatStopwatch.ElapsedMilliseconds, attackerShipId, targetShipId, 
                    damageResult.FinalDamage, damageResult.IsCritical);

                // 🚀 Performance benchmark
                if (combatStopwatch.ElapsedMilliseconds <= 10)
                {
                    _logger.LogInformation("🚀 ULTRA FAST Combat: {TotalMs}ms (EXCELLENT!)", combatStopwatch.ElapsedMilliseconds);
                }
                else if (combatStopwatch.ElapsedMilliseconds > 50)
                {
                    _logger.LogWarning("⚠️ SLOW Combat: {TotalMs}ms (needs optimization)", combatStopwatch.ElapsedMilliseconds);
                }

                return CombatResult.Success(damageResult);
            }
            catch (Exception ex)
            {
                combatStopwatch.Stop();
                _logger.LogError(ex, "❌ Combat Error after {TotalMs}ms", combatStopwatch.ElapsedMilliseconds);
                return CombatResult.Failed("Internal error");
            }
        }

        /// <summary>
        /// Special ability attack
        /// </summary>
        public async Task<CombatResult> ProcessSpecialAbilityAsync(Guid shipId, string abilityType,
            Guid? targetShipId = null)
        {
            try
            {
                var ship = await GetShipFromSessionAsync(shipId);

                if (ship == null)
                {
                    return CombatResult.Failed("Ship not found");
                }

                var stats = await _statsManager.GetRealTimeStatsAsync(shipId);

                return abilityType.ToLower() switch
                {
                    "heal" => await ProcessHealAbilityAsync(ship, stats),
                    "rage" => await ProcessRageAbilityAsync(ship, stats),
                    "shield" => await ProcessShieldAbilityAsync(ship, stats),
                    "aoe" => targetShipId.HasValue
                        ? await ProcessAOEAttackAsync(ship, targetShipId.Value, stats)
                        : CombatResult.Failed("Target required for AOE"),
                    _ => CombatResult.Failed("Unknown ability type")
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing special ability");
                return CombatResult.Failed("Internal error");
            }
        }

        #endregion

        #region Player Session Ship Management

        /// <summary>
        /// Redis'ten ship data getirir - PERFORMANCE OPTIMIZED! 🚀
        /// </summary>
        private async Task<ShipData?> GetShipFromSessionAsync(Guid shipId)
        {
            var stepStopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            try
            {
                // 1. Önce Redis'ten dene - BLAZING FAST! ⚡
                stepStopwatch.Restart();
                var shipDataKey = $"ship:data:{shipId}";
                var shipDataJson = await _database.StringGetAsync(shipDataKey);
                stepStopwatch.Stop();

                if (shipDataJson.HasValue)
                {
                    try
                    {
                        var deserializeStopwatch = System.Diagnostics.Stopwatch.StartNew();
                        var redisShipData = JsonSerializer.Deserialize<ShipData>(shipDataJson);
                        deserializeStopwatch.Stop();
                        
                        if (redisShipData != null)
                        {
                            _logger.LogInformation("🚀 Redis Hit: {RedisMs}ms + Deserialize: {DeserializeMs}ms = {TotalMs}ms | Ship: {ShipId}", 
                                stepStopwatch.ElapsedMilliseconds, 
                                deserializeStopwatch.ElapsedMilliseconds,
                                stepStopwatch.ElapsedMilliseconds + deserializeStopwatch.ElapsedMilliseconds,
                                shipId);
                            return redisShipData;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to deserialize ship data from Redis: {ShipId}", shipId);
                    }
                }

                // 2. Redis'te yoksa DB'den al ve Redis'e kaydet (fallback)
                _logger.LogWarning("⚠️ Redis Miss - Fallback to DB: {ShipId}", shipId);
                
                var dbStopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Player)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                dbStopwatch.Stop();
                _logger.LogInformation("🐌 DB Query: {DbMs}ms | Ship: {ShipId}", dbStopwatch.ElapsedMilliseconds, shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship not found in database: {ShipId}", shipId);
                    return null;
                }

                // DB'den alınan ship'i Redis'e kaydet
                var cacheStopwatch = System.Diagnostics.Stopwatch.StartNew();
                var shipData = ShipData.FromShip(ship);
                var shipDataJsonToSave = JsonSerializer.Serialize(shipData);
                await _database.StringSetAsync(shipDataKey, shipDataJsonToSave, TimeSpan.FromMinutes(30));
                cacheStopwatch.Stop();

                _logger.LogInformation("💾 DB→Redis Cache: DB {DbMs}ms + Cache {CacheMs}ms = {TotalMs}ms | Ship: {ShipId}", 
                    dbStopwatch.ElapsedMilliseconds, 
                    cacheStopwatch.ElapsedMilliseconds,
                    dbStopwatch.ElapsedMilliseconds + cacheStopwatch.ElapsedMilliseconds,
                    shipId);
                    
                return shipData;
            }
            catch (Exception ex)
            {
                stepStopwatch.Stop();
                _logger.LogError(ex, "❌ Ship Session Error after {TotalMs}ms: {ShipId}", stepStopwatch.ElapsedMilliseconds, shipId);
                return null;
            }
        }

        /// <summary>
        /// Ship data'yı Redis'te günceller - PERFORMANCE OPTIMIZED! 🚀
        /// </summary>
        private async Task UpdateShipInSessionAsync(Guid shipId, ShipData shipData)
        {
            try
            {
                // 1. Redis'i HEMEN güncelle - INSTANT UPDATE! ⚡
                var shipDataKey = $"ship:data:{shipId}";
                var shipDataJson = JsonSerializer.Serialize(shipData);
                await _database.StringSetAsync(shipDataKey, shipDataJson, TimeSpan.FromMinutes(30));

                _logger.LogDebug("🚀 Ship data updated in Redis: {ShipId}, Hull: {CurrentHull}/{MaxHull}",
                    shipId, shipData.CurrentHull, shipData.MaxHull);

                // 2. DB güncellemesi ASYNC olarak yap (non-blocking)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                        var dbShip = await context.Ships.FindAsync(shipId);
                        if (dbShip != null)
                        {
                            // Combat-related değişiklikleri güncelle
                            dbShip.SetCurrentHull(shipData.CurrentHull);
                            dbShip.SetCurrentVigor(shipData.CurrentVigor);

                            // Experience ve gold güncellemeleri
                            if (shipData.Experience > dbShip.Experience)
                            {
                                dbShip.SetExperience(shipData.Experience);
                            }

                            if (shipData.Gold != dbShip.Gold)
                            {
                                dbShip.SetGold(shipData.Gold);
                            }

                            if (shipData.Silver != dbShip.Silver)
                            {
                                dbShip.SetSilver(shipData.Silver);
                            }

                            await context.SaveChangesAsync();
                            _logger.LogDebug("💾 Ship data synced to DB: {ShipId}", shipId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Error syncing ship to DB: {ShipId}", shipId);
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error updating ship in session: {ShipId}", shipId);
            }
        }

        #endregion

        #region Combat Validation

        /// <summary>
        /// Attack validation - cooldown ve vigor checks (Range Unity Server'da kontrol edilir)
        /// </summary>
        private async Task<ValidationResult> ValidateAttackAsync(Ship attacker, Ship target, ShipStatsDto attackerStats)
        {
            // Range kontrolü Unity Server'da yapılıyor - burada skip

            // Cooldown check
            // if (_lastAttackTime.TryGetValue(attacker.Id, out var lastAttack))
            // {
            //     var cooldownSeconds = CalculateAttackCooldown(attackerStats);
            //     var timeSinceLastAttack = (DateTime.UtcNow - lastAttack).TotalSeconds;
            //
            //     if (timeSinceLastAttack < cooldownSeconds)
            //     {
            //         return ValidationResult.Invalid(
            //             $"Attack on cooldown ({cooldownSeconds - timeSinceLastAttack:F1}s remaining)");
            //     }
            // }

            // Ammo check artık Redis'te yapılıyor - burada skip

            // Vigor check (for abilities)
            // if (attacker.CurrentVigor < 10) // Minimum vigor for attack
            // {
            //     return ValidationResult.Invalid("Insufficient vigor");
            // }

            return ValidationResult.Valid();
        }

        #endregion

        #region Damage Calculation

        /// <summary>
        /// Damage hesaplama - real-time stats ile
        /// </summary>
        private DamageCalculation CalculateDamage(ShipStatsDto attackerStats, ShipStatsDto targetStats)
        {
            // Base damage
            var baseDamage = attackerStats.AttackPower;

            // Hit chance calculation
            var hitChance = Math.Min(95f, Math.Max(5f, attackerStats.HitRate - (targetStats.Speed * 0.1f)));
            var hitRoll = Random.Shared.NextSingle() * 100f;

            if (hitRoll > hitChance)
            {
                return new DamageCalculation
                {
                    BaseDamage = baseDamage,
                    FinalDamage = 0,
                    IsCritical = false,
                    IsHit = false,
                    HitChance = hitChance
                };
            }

            // Critical hit calculation
            var critChance = attackerStats.CriticalHitChance;
            var critRoll = Random.Shared.NextSingle() * 100f;
            var isCritical = critRoll <= critChance;

            // Final damage calculation
            var finalDamage = baseDamage;

            if (isCritical)
            {
                finalDamage *= attackerStats.CriticalHitMultiplier;
            }

            // Apply armor reduction
            var armorReduction = targetStats.Armor / (targetStats.Armor + 100f);
            finalDamage *= (1f - armorReduction);

            // Random variance (±10%)
            var variance = (Random.Shared.NextSingle() - 0.5f) * 0.2f;
            finalDamage *= (1f + variance);

            return new DamageCalculation
            {
                BaseDamage = baseDamage,
                FinalDamage = Math.Max(1, finalDamage), // Minimum 1 damage
                IsCritical = isCritical,
                IsHit = true,
                HitChance = hitChance,
                ArmorReduction = armorReduction * 100f
            };
        }

        /// <summary>
        /// Attack cooldown hesaplar
        /// </summary>
        private double CalculateAttackCooldown(ShipStatsDto stats)
        {
            var baseCooldown = stats.Cooldown;

            return Math.Max(2.0, baseCooldown); // Minimum 2 seconds
        }

        #endregion

        #region Special Abilities

        /// <summary>
        /// Heal ability
        /// </summary>
        private async Task<CombatResult> ProcessHealAbilityAsync(ShipData ship, ShipStatsDto stats)
        {
            var healAmount = (int)(stats.HealingPower * 1.5f);
            ship.Repair(healAmount);

            // Vigor cost
            ship.TrySpendVigor(20);

            // Update ship in Redis
            await UpdateShipInSessionAsync(ship.ShipId, ship);

            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "Heal",
                AttackerShipId = ship.ShipId,
                TargetShipId = ship.ShipId,
                Damage = -healAmount, // Negative for healing
                Timestamp = DateTime.UtcNow
            });

            return CombatResult.Success(new DamageCalculation { FinalDamage = healAmount });
        }

        /// <summary>
        /// Rage ability - damage boost
        /// </summary>
        private async Task<CombatResult> ProcessRageAbilityAsync(ShipData ship, ShipStatsDto stats)
        {
            // Apply temporary buff (would need buff system)
            ship.TrySpendVigor(30);

            // Update ship in Redis
            await UpdateShipInSessionAsync(ship.ShipId, ship);

            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "Rage",
                AttackerShipId = ship.ShipId,
                TargetShipId = ship.ShipId,
                Timestamp = DateTime.UtcNow
            });

            return CombatResult.Success();
        }

        /// <summary>
        /// Shield ability - damage reduction
        /// </summary>
        private async Task<CombatResult> ProcessShieldAbilityAsync(ShipData ship, ShipStatsDto stats)
        {
            // Apply temporary shield (would need buff system)
            ship.TrySpendVigor(25);

            // Update ship in Redis
            await UpdateShipInSessionAsync(ship.ShipId, ship);

            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "Shield",
                AttackerShipId = ship.ShipId,
                TargetShipId = ship.ShipId,
                Timestamp = DateTime.UtcNow
            });

            return CombatResult.Success();
        }

        /// <summary>
        /// AOE attack
        /// </summary>
        private async Task<CombatResult> ProcessAOEAttackAsync(ShipData attacker, Guid primaryTargetId, ShipStatsDto stats)
        {
            try
            {
                // Find ships in AOE range from session
                var aoeRange = 15.0f; // AOE range (Unity Server range kontrolü yapar)
                var nearbyShips = new List<ShipData>();

                // Get all active ships from session (simplified - in real implementation you'd get from session)
                var activeShipKeys = await _database.ExecuteAsync("KEYS", "ship:data:*");
                var shipKeys = ((RedisResult[])activeShipKeys).Select(x => (string)x).ToArray();

                foreach (var shipKey in shipKeys.Take(10)) // Limit to 10 ships for performance
                {
                    var shipId = Guid.Parse(shipKey.Replace("ship:data:", ""));
                    if (shipId != attacker.ShipId)
                    {
                        var targetShip = await GetShipFromSessionAsync(shipId);
                        if (targetShip != null)
                        {
                            var distance = System.Numerics.Vector3.Distance(attacker.Position, targetShip.Position);
                            if (distance <= aoeRange)
                            {
                                nearbyShips.Add(targetShip);
                            }
                        }
                    }
                }

                var results = new List<DamageCalculation>();

                foreach (var target in nearbyShips.Take(5)) // Max 5 targets
                {
                    var targetStats = await _statsManager.GetRealTimeStatsAsync(target.ShipId);
                    var damageResult = CalculateDamage(stats, targetStats);

                    // AOE damage is reduced
                    damageResult.FinalDamage *= 0.7f;

                    target.TakeDamage((int)damageResult.FinalDamage);
                    results.Add(damageResult);

                    // Update target in session
                    await UpdateShipInSessionAsync(target.ShipId, target);

                    await BroadcastCombatEventAsync(new CombatEvent
                    {
                        EventType = "AOE",
                        AttackerShipId = attacker.ShipId,
                        TargetShipId = target.ShipId,
                        Damage = damageResult.FinalDamage,
                        IsCritical = damageResult.IsCritical,
                        Timestamp = DateTime.UtcNow
                    });
                }

                // High vigor cost
                attacker.TrySpendVigor(50);

                // Update attacker in Redis
                await UpdateShipInSessionAsync(attacker.ShipId, attacker);

                return CombatResult.Success(results.FirstOrDefault() ?? new DamageCalculation());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing AOE attack");
                return CombatResult.Failed("AOE attack failed");
            }
        }

        #endregion

        #region Combat State Management

        /// <summary>
        /// Combat state başlatır
        /// </summary>
        private async Task EnterCombatAsync(Guid ship1Id, Guid ship2Id)
        {
            var combatId = Guid.NewGuid();
            var combatState = new CombatState
            {
                CombatId = combatId,
                Participants = new[] { ship1Id, ship2Id },
                StartTime = DateTime.UtcNow,
                IsActive = true
            };

            _combatStates.TryAdd(combatId, combatState);

            // Redis'e kaydet
            await _database.StringSetAsync($"combat:state:{combatId}",
                JsonSerializer.Serialize(combatState), TimeSpan.FromMinutes(30));
        }

        /// <summary>
        /// Ship destroyed handling - REDIS OPTIMIZED! ⚡
        /// </summary>
        private async Task HandleShipDestroyedAsync(Guid winnerId, Guid loserId)
        {
            var destroyStopwatch = System.Diagnostics.Stopwatch.StartNew();
            
            try
            {
                // ⚡ INSTANT Redis operations - no DB calls!
                var winnerShip = await GetShipFromSessionAsync(winnerId);
                var loserShip = await GetShipFromSessionAsync(loserId);

                if (winnerShip != null)
                {
                    var expGained = 500; // Base experience
                    var goldGained = 250; // Base gold

                    winnerShip.Experience += expGained;
                    winnerShip.Gold += goldGained;

                    // Update winner in Redis (background DB sync)
                    await UpdateShipInSessionAsync(winnerId, winnerShip);
                    
                    _logger.LogInformation("🏆 Winner Rewards: +{ExpGained} EXP, +{GoldGained} Gold | {WinnerId}", 
                        expGained, goldGained, winnerId);
                }

                if (loserShip != null)
                {
                    // Ship already sinking, just ensure Redis consistency
                    await UpdateShipInSessionAsync(loserId, loserShip);
                    
                    _logger.LogInformation("☠️ Ship Sunk: {LoserId}", loserId);
                }

                // Broadcast ship destroyed event (Redis pub/sub)
                await BroadcastCombatEventAsync(new CombatEvent
                {
                    EventType = "ShipDestroyed",
                    AttackerShipId = winnerId,
                    TargetShipId = loserId,
                    Timestamp = DateTime.UtcNow
                });

                destroyStopwatch.Stop();
                
                _logger.LogInformation("Ship destroyed: {Winner} defeated {Loser} in {DestroyMs}ms", 
                    winnerId, loserId, destroyStopwatch.ElapsedMilliseconds);
                    
                // 🚀 Performance check
                if (destroyStopwatch.ElapsedMilliseconds <= 5)
                {
                    _logger.LogInformation("🚀 INSTANT Ship Destroy: {DestroyMs}ms (excellent!)", destroyStopwatch.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                destroyStopwatch.Stop();
                _logger.LogError(ex, "❌ Ship Destroy Error after {DestroyMs}ms: {Winner} vs {Loser}", 
                    destroyStopwatch.ElapsedMilliseconds, winnerId, loserId);
            }
        }

        #endregion

        #region Event Broadcasting

        /// <summary>
        /// Combat event broadcast
        /// </summary>
        private async Task BroadcastCombatEventAsync(CombatEvent combatEvent)
        {
            try
            {
                await _subscriber.PublishAsync(COMBAT_EVENT_CHANNEL, JsonSerializer.Serialize(combatEvent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error broadcasting combat event");
            }
        }

        /// <summary>
        /// Damage event kaydetme
        /// </summary>
        private async Task RecordDamageEventAsync(DamageEvent damageEvent)
        {
            try
            {
                // Memory'de recent damage tracking
                if (!_recentDamage.ContainsKey(damageEvent.TargetShipId))
                {
                    _recentDamage[damageEvent.TargetShipId] = new List<DamageEvent>();
                }

                _recentDamage[damageEvent.TargetShipId].Add(damageEvent);

                // Clean old damage events
                var cutoff = DateTime.UtcNow.AddSeconds(-DAMAGE_HISTORY_SECONDS);
                _recentDamage[damageEvent.TargetShipId].RemoveAll(e => e.Timestamp < cutoff);

                // Broadcast damage event
                await _subscriber.PublishAsync(DAMAGE_EVENT_CHANNEL, JsonSerializer.Serialize(damageEvent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recording damage event");
            }
        }

        #endregion

        #region Combat Subscriptions

        private void InitializeCombatSubscriptions()
        {
            _subscriber.Subscribe(COMBAT_EVENT_CHANNEL,
                (channel, message) => { _ = Task.Run(() => HandleCombatEventAsync(message!)); });
        }

        private Task HandleCombatEventAsync(string message)
        {
            try
            {
                var combatEvent = JsonSerializer.Deserialize<CombatEvent>(message);
                if (combatEvent != null)
                {
                    _logger.LogDebug("Combat event received: {EventType} {Attacker} -> {Target}",
                        combatEvent.EventType, combatEvent.AttackerShipId, combatEvent.TargetShipId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling combat event");
            }

            return Task.CompletedTask;
        }

        #endregion

        #region Public API

        /// <summary>
        /// Ship'in recent damage'ini getirir
        /// </summary>
        public List<DamageEvent> GetRecentDamage(Guid shipId)
        {
            return _recentDamage.TryGetValue(shipId, out var events) ? events.ToList() : new List<DamageEvent>();
        }

        /// <summary>
        /// Combat state'ini getirir
        /// </summary>
        public CombatState? GetCombatState(Guid combatId)
        {
            return _combatStates.TryGetValue(combatId, out var state) ? state : null;
        }

        #endregion

        #region Redis-Based Ammo Management

        /// <summary>
        /// Redis tabanlı aktif gülle kontrolü ve tüketimi
        /// </summary>
        private async Task<(bool success, string message)> CheckAndConsumeActiveCannonballAsync(Guid playerId)
        {
            try
            {
                // Aktif gülle var mı kontrol et
                var activeCannonball = await _activeCannonballManager.GetActiveCannonballAsync(playerId);
                if (activeCannonball == null)
                {
                    return (false, "No active cannonball selected");
                }

                // Yeterli miktar var mı kontrol et
                if (activeCannonball.Quantity <= 0)
                {
                    return (false, "No ammunition");
                }

                // Gülle tüket (kritik seviye kontrolü ile)
                var consumeResult = await _activeCannonballManager.ConsumeActiveCannonballWithCheckAsync(playerId, 1);
                if (!consumeResult)
                {
                    return (false, "Failed to consume ammunition");
                }

                _logger.LogDebug("⚡ Active cannonball consumed: PlayerId={PlayerId}, Code={CannonballCode}, Remaining={Remaining}", 
                    playerId, activeCannonball.CannonballCode, activeCannonball.Quantity - 1);

                return (true, "Ammunition consumed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error in Redis ammo check: {PlayerId}", playerId);
                return (false, "Ammo system error");
            }
        }

        #endregion
    }

    #region Supporting Classes

    public class CombatResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public DamageCalculation? DamageResult { get; set; }

        public static CombatResult Success(DamageCalculation? damage = null) =>
            new() { IsSuccess = true, Message = "Success", DamageResult = damage };

        public static CombatResult Failed(string message) =>
            new() { IsSuccess = false, Message = message };
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string Reason { get; set; } = string.Empty;

        public static ValidationResult Valid() => new() { IsValid = true };
        public static ValidationResult Invalid(string reason) => new() { IsValid = false, Reason = reason };
    }

    public class DamageCalculation
    {
        public float BaseDamage { get; set; }
        public float FinalDamage { get; set; }
        public bool IsCritical { get; set; }
        public bool IsHit { get; set; }
        public float HitChance { get; set; }
        public float ArmorReduction { get; set; }
    }

    public class DamageEvent
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public float Damage { get; set; }
        public bool IsCritical { get; set; }
        public string DamageType { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class CombatEvent
    {
        public string EventType { get; set; } = string.Empty;
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public float Damage { get; set; }
        public bool IsCritical { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class CombatState
    {
        public Guid CombatId { get; set; }
        public Guid[] Participants { get; set; } = Array.Empty<Guid>();
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Redis'te saklanan ship data DTO'su - Combat için gereken tüm bilgiler
    /// </summary>
    public class ShipData
    {
        public Guid ShipId { get; set; }
        public Guid PlayerId { get; set; }
        public System.Numerics.Vector3 Position { get; set; }
        public System.Numerics.Quaternion Rotation { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }
        public int Level { get; set; }
        public int Experience { get; set; }
        public int Gold { get; set; }
        public int Silver { get; set; }
        public ShipType ShipType { get; set; }
        public bool IsInCombat { get; set; }
        public bool IsDocked { get; set; }
        public bool IsSinking { get; set; }
        public DateTime LastActivity { get; set; }
        
        /// <summary>
        /// Ship entity'den ShipData oluşturur
        /// </summary>
        public static ShipData FromShip(Ship ship)
        {
            return new ShipData
            {
                ShipId = ship.Id,
                PlayerId = ship.PlayerId,
                Position = ship.Position,
                Rotation = ship.Rotation,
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
                IsSinking = ship.IsSinking,
                LastActivity = DateTime.UtcNow
            };
        }
        
        /// <summary>
        /// Ship entity'ye damage uygular
        /// </summary>
        public void TakeDamage(int damage)
        {
            CurrentHull = Math.Max(0, CurrentHull - damage);
            if (CurrentHull <= 0)
            {
                IsSinking = true;
            }
        }
        
        /// <summary>
        /// Ship entity'ye heal uygular
        /// </summary>
        public void Repair(int healAmount)
        {
            CurrentHull = Math.Min(MaxHull, CurrentHull + healAmount);
            if (CurrentHull > 0)
            {
                IsSinking = false;
            }
        }
        
        /// <summary>
        /// Vigor harcama
        /// </summary>
        public bool TrySpendVigor(int amount)
        {
            if (CurrentVigor >= amount)
            {
                CurrentVigor = Math.Max(0, CurrentVigor - amount);
                return true;
            }
            return false;
        }
    }

    #endregion
}