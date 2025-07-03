using System.ComponentModel.DataAnnotations;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Cannonball tiplerini tanımlayan static entity
    /// Bu tablo sadece 12 tane cannonball tipini içerir ve nadiren değişir
    /// </summary>
    public class CannonballType
    {
        public int Id { get; private set; }
        
        [Required]
        public int Code { get; private set; } // Unity prefab eşleştirme için unique code
        
        [Required, MaxLength(50)]
        public string Name { get; private set; } = string.Empty;
        
        [Required, MaxLength(200)]
        public string Description { get; private set; } = string.Empty;
        
        // Unity Prefab Bilgileri (Code'dan otomatik generate edilir)
        [MaxLength(100)]
        public string PrefabPath { get; private set; } = string.Empty; // "Prefabs/Cannonballs/StandardIron"
        
        [MaxLength(100)]
        public string ProjectilePrefabPath { get; private set; } = string.Empty; // Fırlatılan gülle prefabı
        
        [MaxLength(100)]
        public string IconPath { get; private set; } = string.Empty; // UI icon yolu
        
        // Combat Stats
        public int BaseDamage { get; private set; } = 50;
        public float RangeBonus { get; private set; } = 0f;
        public float AccuracyBonus { get; private set; } = 0f;
        public float CriticalChanceBonus { get; private set; } = 0f;
        public float SpeedMultiplier { get; private set; } = 1f; // Gülle hızı çarpanı
        
        // Economics
        public int PurchasePrice { get; private set; } = 100;
        public int SellPrice { get; private set; } = 50;
        
        // Requirements
        public int RequiredLevel { get; private set; } = 1;
        public ItemRarity Rarity { get; private set; } = ItemRarity.Common;
        
        // Stacking
        public int MaxStackSize { get; private set; } = 100;
        public int Weight { get; private set; } = 2; // Kg per cannonball
        
        // Special Effects (JSON)
        [MaxLength(1000)]
        public string SpecialEffectsJson { get; private set; } = "{}"; // Özel efektler
        
        // Metadata
        public bool IsActive { get; private set; } = true;
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        #region Constructors

        /// <summary>
        /// EF Core için private constructor
        /// </summary>
        private CannonballType() { }

        /// <summary>
        /// Yeni cannonball tipi oluşturur (Code-based)
        /// </summary>
        public CannonballType(int code, string name, string description)
        {
            Code = code;
            Name = name;
            Description = description;
            
            // Code'dan otomatik prefab path'lerini generate et
            UpdatePrefabPathsFromCode();
            
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Business Methods

        /// <summary>
        /// Code'dan prefab path'lerini otomatik günceller
        /// </summary>
        private void UpdatePrefabPathsFromCode()
        {
            PrefabPath = CannonballCodes.GetPrefabPath(Code);
            ProjectilePrefabPath = CannonballCodes.GetProjectilePrefabPath(Code);
            IconPath = CannonballCodes.GetIconPath(Code);
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Cannonball tipini günceller
        /// </summary>
        public void UpdateStats(int baseDamage, float rangeBonus, float accuracyBonus, float criticalBonus)
        {
            BaseDamage = baseDamage;
            RangeBonus = rangeBonus;
            AccuracyBonus = accuracyBonus;
            CriticalChanceBonus = criticalBonus;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Fiyatlandırma günceller
        /// </summary>
        public void UpdatePricing(int purchasePrice, int sellPrice)
        {
            PurchasePrice = purchasePrice;
            SellPrice = sellPrice;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Code'u günceller ve prefab path'lerini yeniden generate eder
        /// </summary>
        public void UpdateCode(int newCode)
        {
            Code = newCode;
            UpdatePrefabPathsFromCode();
        }

        /// <summary>
        /// Özel efektleri günceller
        /// </summary>
        public void UpdateSpecialEffects(string specialEffectsJson)
        {
            SpecialEffectsJson = specialEffectsJson ?? "{}";
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Requirement'ları günceller
        /// </summary>
        public void UpdateRequirements(int requiredLevel, ItemRarity rarity)
        {
            RequiredLevel = requiredLevel;
            Rarity = rarity;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Stacking bilgilerini günceller
        /// </summary>
        public void UpdateStacking(int maxStackSize, int weight)
        {
            MaxStackSize = maxStackSize;
            Weight = weight;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Aktiflik durumunu değiştirir
        /// </summary>
        public void SetActive(bool isActive)
        {
            IsActive = isActive;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Factory Methods

        /// <summary>
        /// Standard iron cannonball oluşturur
        /// </summary>
        public static CannonballType CreateStandardIron()
        {
            var cannonball = new CannonballType(
                CannonballCodes.STANDARD_IRON,
                "Standard Iron Cannonball",
                "Basic iron cannonball for standard damage"
            );

            cannonball.UpdateStats(50, 0f, 0f, 0f);
            cannonball.UpdatePricing(100, 50);
            cannonball.UpdateRequirements(1, ItemRarity.Common);
            cannonball.UpdateStacking(100, 2);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"explosion_small\", \"trailEffect\": \"iron_trail\"}");

            return cannonball;
        }

        /// <summary>
        /// Heavy iron cannonball oluşturur
        /// </summary>
        public static CannonballType CreateHeavyIron()
        {
            var cannonball = new CannonballType(
                CannonballCodes.HEAVY_IRON,
                "Heavy Iron Cannonball",
                "Heavy damage cannonball with armor piercing capability"
            );

            cannonball.UpdateStats(120, 10f, 5f, 2f);
            cannonball.UpdatePricing(240, 120);
            cannonball.UpdateRequirements(5, ItemRarity.Rare);
            cannonball.UpdateStacking(50, 4);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"explosion_medium\", \"trailEffect\": \"heavy_trail\", \"armorPiercing\": 25}");

            return cannonball;
        }

        /// <summary>
        /// Incendiary cannonball oluşturur
        /// </summary>
        public static CannonballType CreateIncendiary()
        {
            var cannonball = new CannonballType(
                CannonballCodes.INCENDIARY,
                "Incendiary Cannonball",
                "Fire-based cannonball that deals burn damage over time"
            );

            cannonball.UpdateStats(60, 5f, 0f, 5f);
            cannonball.UpdatePricing(300, 150);
            cannonball.UpdateRequirements(8, ItemRarity.Epic);
            cannonball.UpdateStacking(30, 3);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"fire_explosion\", \"trailEffect\": \"fire_trail\", \"burnDamage\": 20, \"burnDuration\": 5}");

            return cannonball;
        }

        /// <summary>
        /// Lightning cannonball oluşturur
        /// </summary>
        public static CannonballType CreateLightning()
        {
            var cannonball = new CannonballType(
                CannonballCodes.LIGHTNING,
                "Lightning Cannonball",
                "Electrified cannonball with chain lightning effect"
            );

            cannonball.UpdateStats(90, 0f, 10f, 8f);
            cannonball.UpdatePricing(500, 250);
            cannonball.UpdateRequirements(12, ItemRarity.Epic);
            cannonball.UpdateStacking(25, 2);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"lightning_explosion\", \"trailEffect\": \"lightning_trail\", \"chainTargets\": 3, \"chainDamage\": 30}");

            return cannonball;
        }

        /// <summary>
        /// Shrapnel cannonball oluşturur
        /// </summary>
        public static CannonballType CreateShrapnel()
        {
            var cannonball = new CannonballType(
                CannonballCodes.SHRAPNEL,
                "Shrapnel Cannonball",
                "Explosive cannonball that creates multiple fragments on impact"
            );

            cannonball.UpdateStats(80, 0f, 5f, 3f);
            cannonball.UpdatePricing(350, 175);
            cannonball.UpdateRequirements(10, ItemRarity.Epic);
            cannonball.UpdateStacking(40, 3);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"shrapnel_explosion\", \"trailEffect\": \"metal_trail\", \"fragments\": 15, \"spreadRadius\": 8}");

            return cannonball;
        }

        /// <summary>
        /// Dragon's Breath legendary cannonball oluşturur
        /// </summary>
        public static CannonballType CreateDragonsBreath()
        {
            var cannonball = new CannonballType(
                CannonballCodes.DRAGONS_BREATH,
                "Dragon's Breath Cannonball",
                "Legendary fire cannonball infused with dragon essence"
            );

            cannonball.UpdateStats(200, 25f, 15f, 20f);
            cannonball.UpdatePricing(1000, 500);
            cannonball.UpdateRequirements(20, ItemRarity.Legendary);
            cannonball.UpdateStacking(10, 5);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"dragon_fire_explosion\", \"trailEffect\": \"dragon_fire_trail\", \"burnDamage\": 50, \"burnDuration\": 10, \"fireAreaDamage\": 100, \"fireAreaRadius\": 15}");

            return cannonball;
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Cannonball'ın kategorisini döner
        /// </summary>
        public string GetCategory()
        {
            return ItemCategoryCode.GetCategoryName(Code);
        }

        /// <summary>
        /// Network için sadece temel bilgileri döner
        /// </summary>
        public object ToNetworkData()
        {
            return new
            {
                Code,
                Name,
                BaseDamage,
                RangeBonus,
                AccuracyBonus,
                CriticalChanceBonus,
                PrefabPath,
                ProjectilePrefabPath,
                IconPath
            };
        }

        #endregion
    }
} 