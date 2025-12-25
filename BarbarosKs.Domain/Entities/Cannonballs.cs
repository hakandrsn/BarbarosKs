using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Cannonball tiplerini tanımlayan static entity
    /// Bu tablo sadece 12 tane cannonball tipini içerir ve nadiren değişir
    /// </summary>
    [Obsolete("Use Items table and ItemType.Cannonball instead. This entity is deprecated.")]
    public class Cannonballs
    {
        public int Id { get; private set; }

        [Required] public int Code { get; private set; }
        [Required, MaxLength(100)] public string Name { get; private set; } = string.Empty;
        [Required, MaxLength(500)] public string Description { get; private set; } = string.Empty;
        [MaxLength(100)] public string IconName { get; private set; } = string.Empty;

        // --- Combat Stats (CSV'den) ---
        public int BaseDamage { get; private set; }
        public float Speed { get; private set; }
        public float RangeBonus { get; private set; }
        public float Cooldown { get; private set; }
        public float CriticalChanceBonus { get; private set; }
        public float CriticalHitMultiplierBonus { get; private set; }
        public float AccuracyBonus { get; private set; }

        // --- Economics ---
        public int PurchasePrice { get; private set; }
        public int SellPrice { get; private set; }
        public int RequiredLevel { get; private set; }
        public ItemRarity Rarity { get; private set; }

        // --- Stacking ---
        public int MaxStackSize { get; private set; }
        public int Weight { get; private set; }

        // --- JSON Data ---
        [MaxLength(2000)] public string SpecialEffectsJson { get; private set; } = "{}";

        public bool IsActive { get; private set; } = true;
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        #region Constructors

        /// <summary>
        /// EF Core için private constructor
        /// </summary>
        private Cannonballs()
        {
        }

        /// <summary>
        /// Yeni cannonball tipi oluşturur (Code-based)
        /// </summary>
        public Cannonballs(int code, string name, string description,
            int baseDamage, float speed, float rangeBonus, float cooldown,
            int purchasePrice, int sellPrice, int requiredLevel, ItemRarity rarity,
            int maxStackSize, int weight, string jsonEffects, float criticalChanceBonus,
            float criticalHitMultiplierBonus)
        {
            Code = code;
            Name = name;
            Description = description;
            BaseDamage = baseDamage;
            Speed = speed;
            RangeBonus = rangeBonus;
            Cooldown = cooldown;
            PurchasePrice = purchasePrice;
            CriticalChanceBonus = criticalChanceBonus;
            CriticalHitMultiplierBonus = criticalHitMultiplierBonus;
            SellPrice = sellPrice;
            RequiredLevel = requiredLevel;
            Rarity = rarity;
            MaxStackSize = maxStackSize;
            Weight = weight;
            SpecialEffectsJson = jsonEffects;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateFromCsv(int damage, float speed, float range, float cooldown, string json)
        {
            BaseDamage = damage;
            Speed = speed;
            RangeBonus = range;
            Cooldown = cooldown;
            SpecialEffectsJson = json;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion
    }
}