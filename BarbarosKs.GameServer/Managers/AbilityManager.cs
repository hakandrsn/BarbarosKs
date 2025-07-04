using System.Collections.Concurrent;
using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.GameServer.Managers
{
    /// <summary>
    /// Ability/Skill sistemi yöneticisi
    /// Henüz database'de yok ama foundation hazır
    /// Space attack dışındaki tüm yetenekler buradan yönetilecek
    /// </summary>
    public class AbilityManager
    {
        private readonly ILogger<AbilityManager> _logger;
        private readonly GameWorld _gameWorld;
        private readonly ShipStatsManager _statsManager;

        // Ability tracking
        private readonly ConcurrentDictionary<Guid, ShipAbilityState> _shipAbilityStates = new();
        private readonly ConcurrentDictionary<string, AbilityDefinition> _abilityDefinitions = new();

        public AbilityManager(
            ILogger<AbilityManager> logger,
            GameWorld gameWorld,
            ShipStatsManager statsManager)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _gameWorld = gameWorld ?? throw new ArgumentNullException(nameof(gameWorld));
            _statsManager = statsManager ?? throw new ArgumentNullException(nameof(statsManager));

            InitializeBuiltInAbilities();
        }

        /// <summary>
        /// Built-in ability'leri başlatır (database öncesi geçici)
        /// </summary>
        private void InitializeBuiltInAbilities()
        {
            // Heal Ability
            _abilityDefinitions.TryAdd("heal", new AbilityDefinition
            {
                Id = "heal",
                Name = "Repair Ship",
                Description = "Gemini onarır ve can yeniler",
                CooldownSeconds = 30,
                VigorCost = 20,
                Range = 0, // Self targeting
                BasePower = 50,
                Duration = 0,
                RequiredLevel = 1
            });

            // Rage Ability
            _abilityDefinitions.TryAdd("rage", new AbilityDefinition
            {
                Id = "rage",
                Name = "Battle Rage",
                Description = "Saldırı gücünü geçici olarak artırır",
                CooldownSeconds = 60,
                VigorCost = 30,
                Range = 0,
                BasePower = 25, // +25% attack power
                Duration = 15, // 15 seconds
                RequiredLevel = 5
            });

            // Shield Ability
            _abilityDefinitions.TryAdd("shield", new AbilityDefinition
            {
                Id = "shield",
                Name = "Protective Shield",
                Description = "Hasarı azaltan kalkan oluşturur",
                CooldownSeconds = 45,
                VigorCost = 25,
                Range = 0,
                BasePower = 30, // -30% incoming damage
                Duration = 10, // 10 seconds
                RequiredLevel = 3
            });

            _logger.LogInformation("Initialized {Count} built-in abilities", _abilityDefinitions.Count);
        }

        /// <summary>
        /// Ship için ability state'ini başlatır
        /// </summary>
        public void InitializeShipAbilities(Guid shipId, int shipLevel)
        {
            try
            {
                var abilityState = new ShipAbilityState
                {
                    ShipId = shipId,
                    ShipLevel = shipLevel,
                    AbilityCooldowns = new Dictionary<string, DateTime>(),
                    ActiveBuffs = new Dictionary<string, ActiveBuff>(),
                    UnlockedAbilities = GetUnlockedAbilities(shipLevel)
                };

                _shipAbilityStates.TryAdd(shipId, abilityState);

                _logger.LogDebug("Initialized abilities for ship {ShipId}, level {Level}, unlocked: {Count}",
                    shipId, shipLevel, abilityState.UnlockedAbilities.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing abilities for ship {ShipId}", shipId);
            }
        }

        /// <summary>
        /// Level'a göre unlock edilmiş ability'leri getirir
        /// </summary>
        private List<string> GetUnlockedAbilities(int shipLevel)
        {
            return _abilityDefinitions.Values
                .Where(ability => ability.RequiredLevel <= shipLevel)
                .Select(ability => ability.Id)
                .ToList();
        }

        /// <summary>
        /// Ship disconnected olduğunda ability state'ini temizler
        /// </summary>
        public void RemoveShipAbilityState(Guid shipId)
        {
            _shipAbilityStates.TryRemove(shipId, out _);
            _logger.LogDebug("Removed ability state for ship {ShipId}", shipId);
        }
    }

    #region Supporting Classes

    public class AbilityDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public double CooldownSeconds { get; set; }
        public int VigorCost { get; set; }
        public float Range { get; set; }
        public float BasePower { get; set; }
        public double Duration { get; set; }
        public int RequiredLevel { get; set; }
    }

    public class ShipAbilityState
    {
        public Guid ShipId { get; set; }
        public int ShipLevel { get; set; }
        public Dictionary<string, DateTime> AbilityCooldowns { get; set; } = new();
        public Dictionary<string, ActiveBuff> ActiveBuffs { get; set; } = new();
        public List<string> UnlockedAbilities { get; set; } = new();
    }

    public class ActiveBuff
    {
        public string AbilityId { get; set; } = string.Empty;
        public string BuffType { get; set; } = string.Empty;
        public float Power { get; set; }
        public DateTime StartTime { get; set; }
        public double Duration { get; set; }
        public bool IsActive { get; set; }
    }

    #endregion
} 