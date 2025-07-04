using System.Collections.Concurrent;
using System.Text.Json;
using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace BarbarosKs.GameServer.Managers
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
        private readonly GameWorld _gameWorld;
        private readonly ShipStatsManager _statsManager;
        private AmmoManager? _ammoManager;
        private AOIManager? _aoiManager;

        // Combat tracking
        private readonly ConcurrentDictionary<Guid, CombatState> _combatStates = new();
        private readonly ConcurrentDictionary<Guid, DateTime> _lastAttackTime = new();
        private readonly ConcurrentDictionary<Guid, List<DamageEvent>> _recentDamage = new();

        // Combat configuration
        private const float BASE_ATTACK_RANGE = 25.0f;
        private const float CRITICAL_HIT_MULTIPLIER = 2.0f;
        private const int DAMAGE_HISTORY_SECONDS = 10;

        // Redis channels
        private const string COMBAT_EVENT_CHANNEL = "combat:events";
        private const string DAMAGE_EVENT_CHANNEL = "damage:events";

        public CombatManager(
            ILogger<CombatManager> logger,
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

            InitializeCombatSubscriptions();
        }

        /// <summary>
        /// Manager'ları inject eder (circular dependency'yi önlemek için)
        /// </summary>
        public void InjectManagers(AmmoManager ammoManager, AOIManager aoiManager)
        {
            _ammoManager = ammoManager;
            _aoiManager = aoiManager;
        }

        #region Combat Actions

        /// <summary>
        /// Primary attack action - real-time stats ve ammo sistemi ile
        /// </summary>
        public async Task<CombatResult> ProcessPrimaryAttackAsync(Guid attackerShipId, Guid targetShipId)
        {
            try
            {
                // Get ships
                if (!_gameWorld.TryGetShip(attackerShipId, out var attacker) ||
                    !_gameWorld.TryGetShip(targetShipId, out var target))
                {
                    return CombatResult.Failed("Ship not found");
                }

                // AMMO CHECK - Space attack için gülle kontrolü
                if (_ammoManager != null)
                {
                    var ammoResult = await _ammoManager.CheckAndConsumeAmmoAsync(attackerShipId, "space");
                    if (!ammoResult.IsSuccess)
                    {
                        return CombatResult.Failed(ammoResult.Message);
                    }
                }

                // Get real-time stats (ammo consume'dan sonra gülle bonusları güncel olacak)
                var attackerStats = await _statsManager.GetRealTimeStatsAsync(attackerShipId);
                var targetStats = await _statsManager.GetRealTimeStatsAsync(targetShipId);

                // Validation checks
                var validation = await ValidateAttackAsync(attacker, target, attackerStats);
                if (!validation.IsValid)
                {
                    return CombatResult.Failed(validation.Reason);
                }

                // AOI check - sadece görülebilir hedeflere saldırı
                if (_aoiManager != null)
                {
                    var enemiesInRange = _aoiManager.GetEnemiesInCombatRange(attackerShipId, attacker.Position, BASE_ATTACK_RANGE);
                    if (!enemiesInRange.Contains(targetShipId))
                    {
                        return CombatResult.Failed("Target not in combat range");
                    }
                }

                // Enter combat if not already
                await EnterCombatAsync(attackerShipId, targetShipId);

                // Calculate damage
                var damageResult = CalculateDamage(attackerStats, targetStats);
                
                // Apply damage
                target.TakeDamage((int)damageResult.FinalDamage);

                // Record damage event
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

                // Update cooldowns
                _lastAttackTime[attackerShipId] = DateTime.UtcNow;

                // Broadcast combat event
                await BroadcastCombatEventAsync(new CombatEvent
                {
                    EventType = "Attack",
                    AttackerShipId = attackerShipId,
                    TargetShipId = targetShipId,
                    Damage = damageResult.FinalDamage,
                    IsCritical = damageResult.IsCritical,
                    Timestamp = DateTime.UtcNow
                });

                // Check if target is destroyed
                if (target.IsSinking)
                {
                    await HandleShipDestroyedAsync(attackerShipId, targetShipId);
                }

                _logger.LogInformation("Primary attack: {Attacker} -> {Target}, Damage: {Damage}, Critical: {IsCritical}",
                    attackerShipId, targetShipId, damageResult.FinalDamage, damageResult.IsCritical);

                return CombatResult.Success(damageResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing primary attack");
                return CombatResult.Failed("Internal error");
            }
        }

        /// <summary>
        /// Special ability attack
        /// </summary>
        public async Task<CombatResult> ProcessSpecialAbilityAsync(Guid shipId, string abilityType, Guid? targetShipId = null)
        {
            try
            {
                if (!_gameWorld.TryGetShip(shipId, out var ship))
                {
                    return CombatResult.Failed("Ship not found");
                }

                var stats = await _statsManager.GetRealTimeStatsAsync(shipId);

                return abilityType.ToLower() switch
                {
                    "heal" => await ProcessHealAbilityAsync(ship, stats),
                    "rage" => await ProcessRageAbilityAsync(ship, stats),
                    "shield" => await ProcessShieldAbilityAsync(ship, stats),
                    "aoe" => targetShipId.HasValue ? await ProcessAOEAttackAsync(ship, targetShipId.Value, stats) 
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

        #region Combat Validation

        /// <summary>
        /// Attack validation - range, cooldown, ammo checks
        /// </summary>
        private async Task<ValidationResult> ValidateAttackAsync(Ship attacker, Ship target, ShipStatsDto attackerStats)
        {
            // Range check
            var distance = System.Numerics.Vector3.Distance(attacker.Position, target.Position);
            var attackRange = BASE_ATTACK_RANGE + attackerStats.Speed * 0.1f; // Range bonus from speed
            
            if (distance > attackRange)
            {
                return ValidationResult.Invalid("Target out of range");
            }

            // Cooldown check
            if (_lastAttackTime.TryGetValue(attacker.Id, out var lastAttack))
            {
                var cooldownSeconds = CalculateAttackCooldown(attackerStats);
                var timeSinceLastAttack = (DateTime.UtcNow - lastAttack).TotalSeconds;
                
                if (timeSinceLastAttack < cooldownSeconds)
                {
                    return ValidationResult.Invalid($"Attack on cooldown ({cooldownSeconds - timeSinceLastAttack:F1}s remaining)");
                }
            }

            // Ammo check
            if (!attacker.CanFire())
            {
                return ValidationResult.Invalid("No ammunition");
            }

            // Vigor check (for abilities)
            if (attacker.CurrentVigor < 10) // Minimum vigor for attack
            {
                return ValidationResult.Invalid("Insufficient vigor");
            }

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
            var baseDamage = attackerStats.AttackPower + attackerStats.CannonPower;
            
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
                finalDamage *= attackerStats.CriticalHitDamage / 100f;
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
            var baseCooldown = 15.0; // Base 15 seconds
            var speedReduction = stats.Speed * 0.02; // Speed reduces cooldown
            
            return Math.Max(5.0, baseCooldown - speedReduction); // Minimum 5 seconds
        }

        #endregion

        #region Special Abilities

        /// <summary>
        /// Heal ability
        /// </summary>
        private async Task<CombatResult> ProcessHealAbilityAsync(Ship ship, ShipStatsDto stats)
        {
            var healAmount = (int)(stats.HealingPower * 1.5f);
            ship.Repair(healAmount);
            
            // Vigor cost
            ship.TrySpendVigor(20);

            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "Heal",
                AttackerShipId = ship.Id,
                TargetShipId = ship.Id,
                Damage = -healAmount, // Negative for healing
                Timestamp = DateTime.UtcNow
            });

            return CombatResult.Success(new DamageCalculation { FinalDamage = healAmount });
        }

        /// <summary>
        /// Rage ability - damage boost
        /// </summary>
        private async Task<CombatResult> ProcessRageAbilityAsync(Ship ship, ShipStatsDto stats)
        {
            // Apply temporary buff (would need buff system)
            ship.TrySpendVigor(30);

            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "Rage",
                AttackerShipId = ship.Id,
                TargetShipId = ship.Id,
                Timestamp = DateTime.UtcNow
            });

            return CombatResult.Success();
        }

        /// <summary>
        /// Shield ability - damage reduction
        /// </summary>
        private async Task<CombatResult> ProcessShieldAbilityAsync(Ship ship, ShipStatsDto stats)
        {
            // Apply temporary shield (would need buff system)
            ship.TrySpendVigor(25);

            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "Shield",
                AttackerShipId = ship.Id,
                TargetShipId = ship.Id,
                Timestamp = DateTime.UtcNow
            });

            return CombatResult.Success();
        }

        /// <summary>
        /// AOE attack
        /// </summary>
        private async Task<CombatResult> ProcessAOEAttackAsync(Ship attacker, Guid primaryTargetId, ShipStatsDto stats)
        {
            // Find ships in AOE range
            var aoeRange = BASE_ATTACK_RANGE * 0.6f; // 60% of normal range
            var nearbyShips = _gameWorld.GetActiveShips()
                .Where(ship => ship.Id != attacker.Id &&
                              System.Numerics.Vector3.Distance(attacker.Position, ship.Position) <= aoeRange)
                .Take(5) // Max 5 targets
                .ToList();

            var results = new List<DamageCalculation>();

            foreach (var target in nearbyShips)
            {
                var targetStats = await _statsManager.GetRealTimeStatsAsync(target.Id);
                var damageResult = CalculateDamage(stats, targetStats);
                
                // AOE damage is reduced
                damageResult.FinalDamage *= 0.7f;
                
                target.TakeDamage((int)damageResult.FinalDamage);
                results.Add(damageResult);

                await BroadcastCombatEventAsync(new CombatEvent
                {
                    EventType = "AOE",
                    AttackerShipId = attacker.Id,
                    TargetShipId = target.Id,
                    Damage = damageResult.FinalDamage,
                    IsCritical = damageResult.IsCritical,
                    Timestamp = DateTime.UtcNow
                });
            }

            // High vigor cost
            attacker.TrySpendVigor(50);

            return CombatResult.Success(results.FirstOrDefault() ?? new DamageCalculation());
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
        /// Ship destroyed handling
        /// </summary>
        private async Task HandleShipDestroyedAsync(Guid winnerId, Guid loserId)
        {
            // Award experience and loot
            if (_gameWorld.TryGetShip(winnerId, out var winner))
            {
                var expGained = 500; // Base experience
                var goldGained = 250; // Base gold

                winner.AddExperience(expGained);
                winner.RecordVictory(goldGained, expGained);
            }

            if (_gameWorld.TryGetShip(loserId, out var loser))
            {
                loser.RecordDefeat();
            }

            // Broadcast ship destroyed event
            await BroadcastCombatEventAsync(new CombatEvent
            {
                EventType = "ShipDestroyed",
                AttackerShipId = winnerId,
                TargetShipId = loserId,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Ship destroyed: {Winner} defeated {Loser}", winnerId, loserId);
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
            _subscriber.Subscribe(COMBAT_EVENT_CHANNEL, (channel, message) =>
            {
                _ = Task.Run(() => HandleCombatEventAsync(message));
            });
        }

        private async Task HandleCombatEventAsync(string message)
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

    #endregion
}
