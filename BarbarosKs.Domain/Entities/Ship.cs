using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Numerics;
using System.Text.Json;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Domain.Entities
{
    public class Ship
    {
        private Ship()
        {
        } // EF Core

        public Ship(string name, ShipType type, Guid playerId, Guid accountId, ShipBaseStats initialStats)
        {
            Id = Guid.NewGuid();
            Name = name;
            Type = type;
            PlayerId = playerId;
            AccountId = accountId;

            ApplyBaseStats(initialStats);

            // Can ve Vigor full başlar
            CurrentHull = MaxHull;
            CurrentVigor = MaxVigor;
            Level = 1;

            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
            IsActive = true;
            IsDocked = true;
        }

        #region Core Properties

        [Key] public Guid Id { get; private set; }
        [Required, MaxLength(50)] public string Name { get; private set; } = null!;
        [Required] public ShipType Type { get; private set; }

        // --- Transform (Vector3 & Quaternion Mapping) ---
        public float PositionX { get; private set; }
        public float PositionY { get; private set; }
        public float PositionZ { get; private set; }
        public float RotationX { get; private set; }
        public float RotationY { get; private set; }
        public float RotationZ { get; private set; }
        public float RotationW { get; private set; }

        [NotMapped]
        public Vector3 Position
        {
            get => new(PositionX, PositionY, PositionZ);
            private set
            {
                PositionX = value.X;
                PositionY = value.Y;
                PositionZ = value.Z;
            }
        }

        [NotMapped]
        public Quaternion Rotation
        {
            get => new(RotationX, RotationY, RotationZ, RotationW);
            private set
            {
                RotationX = value.X;
                RotationY = value.Y;
                RotationZ = value.Z;
                RotationW = value.W;
            }
        }

        public bool IsActive { get; private set; }

        public int? ActiveCannonballCode { get; private set; } // Legacy & New System Unified
        public bool IsDocked { get; private set; } = true;
        public bool IsInCombat { get; private set; } = false;
        public bool IsSinking => CurrentHull <= 0;

        public void Activate()
        {
            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Stats & Progression

        // --- Anlık Değerler ---
        public int CurrentHull { get; private set; }
        public int MaxHull { get; private set; }
        public int CurrentVigor { get; private set; }
        public int MaxVigor { get; private set; }

        // --- Base Stats (Gemi Tipi ve Levele Göre) ---
        public float AttackPower { get; private set; }
        public float Range { get; private set; }
        public float Cooldown { get; private set; }
        public float Armor { get; private set; }
        public float Speed { get; private set; }
        public float Maneuverability { get; private set; }
        public float HitRate { get; private set; }
        public float CriticalHitChance { get; private set; }
        public float CriticalHitMultiplier { get; private set; }
        public float DodgeChance { get; private set; }

        // --- Skill Stats ---
        public float SkillPower { get; private set; }
        public float SkillCooldownReduction { get; private set; }

        // --- Healing Stats ---
        public float HealingPower { get; private set; }
        public float HealingHitRate { get; private set; }
        public float HealingCriticalChance { get; private set; }
        public float HealingCriticalMultiplier { get; private set; }
        public float HealingRange { get; private set; }

        // --- Utility Stats ---
        public int TradeCapacity { get; private set; }
        public float ExplorationRange { get; private set; }

        // --- Progression ---
        public int Level { get; private set; } = 1;
        public long Experience { get; private set; } = 0;
        public long RequiredExperienceForNextLevel => (long)(Level * 1000 * 1.25);

        // --- Economy ---
        public int Gold { get; private set; } = 0;
        public int Silver { get; private set; } = 5000;

        // --- Combat Records ---
        public int Victories { get; private set; }
        public int Defeats { get; private set; }
        public int TotalDamageDealt { get; private set; }
        public int TotalDamageTaken { get; private set; }

        #endregion

        #region Inventory & Relations

        public int InventoryLength { get; set; } = 15;
        public float MaxHoldWeight { get; private set; } = 100;

        // Navigation Properties
        [Required] public Guid AccountId { get; private set; }
        [Required] public Guid PlayerId { get; private set; }
        [ForeignKey(nameof(PlayerId))] public Player? Player { get; private set; }

        // Unified Inventory (Gülleler, Ekipmanlar, Kargo hepsi burada)
        public ICollection<InventoryItem> Inventory { get; private set; } = new List<InventoryItem>();

        // Crew
        public ICollection<ShipCrew> Crew { get; private set; } = new List<ShipCrew>();

        // Metadata
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        #endregion

        #region Actions (Business Logic)

        public void UpdateTransform(Vector3 position, Quaternion rotation)
        {
            Position = position;
            Rotation = rotation;
            UpdatedAt = DateTime.UtcNow;
        }

        public void SetDockedStatus(bool docked)
        {
            IsDocked = docked;
            UpdatedAt = DateTime.UtcNow;
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsSinking) return;
            CurrentHull = Math.Max(0, CurrentHull - amount);
            TotalDamageTaken += amount;

            // Phase 24: Death Scenario
            if (CurrentHull <= 0)
            {
                // IsSinking property check <= 0 so it effectively becomes true
                // We might want to trigger events here or set a specific flag if IsSinking wasn't dynamic
                // But IsSinking => CurrentHull <= 0 ensures it's reactive.
                // Todo: Apply penalties (Phase 24)
            }

            UpdatedAt = DateTime.UtcNow;
        }

        // Phase 20: Leveling
        public void AddExperience(long amount)
        {
            if (amount <= 0) return;
            Experience += amount;

            // Level Up Check
            while (Experience >= RequiredExperienceForNextLevel && Level < 50) // MaxLevel 50 (GameConstants)
            {
                Experience -= RequiredExperienceForNextLevel;
                Level++;

                // Stat Increase (Simple Logic)
                MaxHull += 50;
                MaxVigor += 20;
                // Full Heal on Level Up?
                CurrentHull = MaxHull;
                CurrentVigor = MaxVigor;
            }

            UpdatedAt = DateTime.UtcNow;
        }

        public void Repair(int amount)
        {
            if (amount <= 0 || IsSinking) return;
            CurrentHull = Math.Min(CurrentHull + amount, MaxHull);
            UpdatedAt = DateTime.UtcNow;
        }

        public bool TrySpendVigor(int amount)
        {
            if (amount <= 0 || CurrentVigor < amount) return false;
            CurrentVigor -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        #endregion

        #region Stat Calculation Engine (Optimized)

        private void ApplyBaseStats(ShipBaseStats stats)
        {
            AttackPower = stats.AttackPower;
            Range = stats.Range;
            Cooldown = stats.Cooldown;
            Armor = stats.Armor;
            Speed = stats.Speed;
            Maneuverability = stats.Maneuverability;
            HitRate = stats.HitRate;
            CriticalHitChance = stats.CriticalHitChance;
            CriticalHitMultiplier = stats.CriticalHitMultiplier;
            SkillPower = stats.SkillPower;
            SkillCooldownReduction = stats.SkillCooldownReduction;
            DodgeChance = stats.DodgeChance;
            HealingPower = stats.HealingPower;
            HealingHitRate = stats.HealingHitRate;
            HealingCriticalChance = stats.HealingCriticalChance;
            HealingCriticalMultiplier = stats.HealingCriticalMultiplier;
            HealingRange = stats.HealingRange;
            MaxHull = stats.MaxHull;
            MaxVigor = stats.MaxVigor;
            TradeCapacity = stats.TradeCapacity;
            ExplorationRange = stats.ExplorationRange;
        }

        #endregion
    }
}