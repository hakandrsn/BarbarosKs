using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Cannonball tiplerini tanımlayan static entity
    /// Bu tablo sadece 12 tane cannonball tipini içerir ve nadiren değişir
    /// </summary>
    public class Cannonballs
    {
        public int Id { get; private set; }

        [Required] public int Code { get; private set; } // Unity prefab eşleştirme için unique code

        [Required, MaxLength(50)] public string Name { get; private set; } = string.Empty;

        [Required, MaxLength(200)] public string Description { get; private set; } = string.Empty;

        [MaxLength(100)] public string IconName { get; private set; } = string.Empty; // UI icon yolu

        // Combat Stats
        public int BaseDamage { get; private set; } = 50;
        public float RangeBonus { get; private set; } = 0f;
        
        public float AccuracyBonus { get; private set; } 
        
        public float CriticalHitMultiplierBonus { get; private set; }
        public float CriticalChanceBonus { get; private set; } = 0f;
        // Economics
        public int PurchasePrice { get; private set; } = 100;
        public int SellPrice { get; private set; } = 50;

        // Requirements
        public int RequiredLevel { get; private set; } = 1;
        public ItemRarity Rarity { get; private set; } = ItemRarity.Common;

        // Stacking
        public int MaxStackSize { get; private set; } = 10000;
        public int Weight { get; private set; } = 1; // Kg 100 per cannonball

        // Special Effects (JSON)
        [MaxLength(1000)] public string SpecialEffectsJson { get; private set; } = "{}"; // Özel efektler

        // Metadata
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
        public Cannonballs(int code, string name, string description)
        {
            Code = code;
            Name = name;
            Description = description;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Business Methods

        /// <summary>
        /// Cannonball tipini günceller
        /// </summary>
        public void UpdateStats(int baseDamage, float rangeBonus, float accuracyBonus, float criticalBonus)
        {
            BaseDamage = baseDamage;
            RangeBonus = rangeBonus;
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
        /// Taş güllesi oluşturur
        /// </summary>
        public static Cannonballs CreateStoneCannonball()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.STONE_CANNONBALL,
                "Taş Güllesi",
                "Temel taş güllesi, düşük hasarlı ama ucuz"
            );

            cannonball.UpdateStats(40, 0f, 0f, 0f);
            cannonball.UpdatePricing(50, 25);
            cannonball.UpdateRequirements(1, ItemRarity.Common);
            cannonball.UpdateStacking(100, 1);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"stone_impact\", \"trailEffect\": \"stone_trail\"}");

            return cannonball;
        }

        /// <summary>
        /// Demir gülle oluşturur
        /// </summary>
        public static Cannonballs CreateIronCannonball()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.IRON_CANNONBALL,
                "Demir Gülle",
                "Standart demir gülle, orta hasarlı"
            );

            cannonball.UpdateStats(60, 0f, 0f, 0f);
            cannonball.UpdatePricing(100, 50);
            cannonball.UpdateRequirements(1, ItemRarity.Common);
            cannonball.UpdateStacking(100, 2);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"iron_impact\", \"trailEffect\": \"iron_trail\"}");

            return cannonball;
        }

        /// <summary>
        /// Zırh delici gülle oluşturur
        /// </summary>
        public static Cannonballs CreateArmorPiercing()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.ARMOR_PIERCING,
                "Zırh Delici Gülle",
                "Zırh delici özelliği olan gülle, yüksek hasar"
            );

            cannonball.UpdateStats(80, 5f, 5f, 2f);
            cannonball.UpdatePricing(200, 100);
            cannonball.UpdateRequirements(5, ItemRarity.Rare);
            cannonball.UpdateStacking(50, 3);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"armor_pierce_impact\", \"trailEffect\": \"piercing_trail\", \"armorPiercing\": 25}");

            return cannonball;
        }

        /// <summary>
        /// Zincir güllesi oluşturur
        /// </summary>
        public static Cannonballs CreateChainShot()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.CHAIN_SHOT,
                "Zincir Güllesi",
                "Yelkenlere ve tayfaya ekstra hasar veren zincir güllesi"
            );

            cannonball.UpdateStats(70, 10f, 0f, 3f);
            cannonball.UpdatePricing(250, 125);
            cannonball.UpdateRequirements(6, ItemRarity.Rare);
            cannonball.UpdateStacking(40, 4);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"chain_impact\", \"trailEffect\": \"chain_trail\", \"sailDamage\": 50, \"crewDamage\": 30}");

            return cannonball;
        }

        /// <summary>
        /// Alevli gülle oluşturur
        /// </summary>
        public static Cannonballs CreateFireBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.FIRE_BALL,
                "Alevli Gülle",
                "Sürekli ateş hasarı veren alevli gülle"
            );

            cannonball.UpdateStats(65, 5f, 0f, 5f);
            cannonball.UpdatePricing(300, 150);
            cannonball.UpdateRequirements(8, ItemRarity.Rare);
            cannonball.UpdateStacking(30, 3);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"fire_explosion\", \"trailEffect\": \"fire_trail\", \"burnDamage\": 20, \"burnDuration\": 5}");

            return cannonball;
        }

        /// <summary>
        /// Şok güllesi oluşturur
        /// </summary>
        public static Cannonballs CreateShockBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.SHOCK_BALL,
                "Şok Güllesi",
                "Elektrik hasarı veren ve zincir etkisi olan gülle"
            );

            cannonball.UpdateStats(75, 0f, 10f, 8f);
            cannonball.UpdatePricing(400, 200);
            cannonball.UpdateRequirements(10, ItemRarity.Rare);
            cannonball.UpdateStacking(25, 2);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"shock_explosion\", \"trailEffect\": \"lightning_trail\", \"chainTargets\": 3, \"chainDamage\": 30}");

            return cannonball;
        }

        /// <summary>
        /// Çivili gülle oluşturur
        /// </summary>
        public static Cannonballs CreateSpikedBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.SPIKED_BALL,
                "Çivili Gülle",
                "Çivili yüzey ile kritik hasarı artıran gülle"
            );

            cannonball.UpdateStats(90, 5f, 5f, 15f);
            cannonball.UpdatePricing(600, 300);
            cannonball.UpdateRequirements(15, ItemRarity.Epic);
            cannonball.UpdateStacking(20, 4);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"spike_explosion\", \"trailEffect\": \"spike_trail\", \"bleedDamage\": 25, \"bleedDuration\": 8}");

            return cannonball;
        }

        /// <summary>
        /// Mahvedici gülle oluşturur
        /// </summary>
        public static Cannonballs CreateDevastatingBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.DEVASTATING_BALL,
                "Mahvedici Gülle",
                "Efsanevi güç ile çok yüksek hasar veren gülle"
            );

            cannonball.UpdateStats(150, 20f, 15f, 20f);
            cannonball.UpdatePricing(800, 400);
            cannonball.UpdateRequirements(18, ItemRarity.Epic);
            cannonball.UpdateStacking(15, 5);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"devastation_explosion\", \"trailEffect\": \"devastation_trail\", \"areaDamage\": 80, \"areaRadius\": 12}");

            return cannonball;
        }

        /// <summary>
        /// Şarapnel güllesi oluşturur
        /// </summary>
        public static Cannonballs CreateShrapnelBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.SHRAPNEL_BALL,
                "Şarapnel Güllesi",
                "Patlama anında çok sayıda parçacığa ayrılan gülle"
            );

            cannonball.UpdateStats(110, 0f, 5f, 12f);
            cannonball.UpdatePricing(700, 350);
            cannonball.UpdateRequirements(16, ItemRarity.Epic);
            cannonball.UpdateStacking(18, 4);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"shrapnel_explosion\", \"trailEffect\": \"metal_trail\", \"fragments\": 15, \"spreadRadius\": 10}");

            return cannonball;
        }

        /// <summary>
        /// Zehirli gülle oluşturur
        /// </summary>
        public static Cannonballs CreatePoisonBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.POISON_BALL,
                "Zehirli Gülle",
                "Zehir hasarı veren gülle, sürekli hasar verir"
            );

            cannonball.UpdateStats(55, 0f, 0f, 4f);
            cannonball.UpdatePricing(280, 140);
            cannonball.UpdateRequirements(7, ItemRarity.Rare);
            cannonball.UpdateStacking(35, 3);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"poison_cloud\", \"trailEffect\": \"poison_trail\", \"poisonDamage\": 15, \"poisonDuration\": 8}");

            return cannonball;
        }

        /// <summary>
        /// Buz güllesi oluşturur
        /// </summary>
        public static Cannonballs CreateIceBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.ICE_BALL,
                "Buz Güllesi",
                "Dondurucu gülle, düşmanı yavaşlatır"
            );

            cannonball.UpdateStats(50, 0f, 8f, 3f);
            cannonball.UpdatePricing(260, 130);
            cannonball.UpdateRequirements(6, ItemRarity.Rare);
            cannonball.UpdateStacking(40, 2);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"ice_explosion\", \"trailEffect\": \"ice_trail\", \"slowEffect\": 50, \"slowDuration\": 6}");

            return cannonball;
        }

        /// <summary>
        /// Mistik gülle oluşturur
        /// </summary>
        public static Cannonballs CreateMysticBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.MYSTIC_BALL,
                "Mistik Gülle",
                "Büyülü gülle, mana hasarı verir"
            );

            cannonball.UpdateStats(70, 8f, 3f, 6f);
            cannonball.UpdatePricing(350, 175);
            cannonball.UpdateRequirements(9, ItemRarity.Rare);
            cannonball.UpdateStacking(30, 2);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"mystic_explosion\", \"trailEffect\": \"mystic_trail\", \"manaDrain\": 30, \"magicDamage\": 25}");

            return cannonball;
        }

        /// <summary>
        /// Işık güllesi oluşturur
        /// </summary>
        public static Cannonballs CreateLightBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.LIGHT_BALL,
                "Işık Güllesi",
                "Kutsal gülle, karanlık yaratıklara ekstra hasar"
            );

            cannonball.UpdateStats(65, 12f, 10f, 8f);
            cannonball.UpdatePricing(380, 190);
            cannonball.UpdateRequirements(11, ItemRarity.Rare);
            cannonball.UpdateStacking(25, 2);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"holy_explosion\", \"trailEffect\": \"light_trail\", \"holyDamage\": 40, \"blindEffect\": 3}");

            return cannonball;
        }

        /// <summary>
        /// Karanlık gülle oluşturur
        /// </summary>
        public static Cannonballs CreateDarkBall()
        {
            var cannonball = new Cannonballs(
                CannonballCodes.DARK_BALL,
                "Karanlık Gülle",
                "Kara büyü güllesi, can emerek hasarını artırır"
            );

            cannonball.UpdateStats(75, 5f, 0f, 10f);
            cannonball.UpdatePricing(420, 210);
            cannonball.UpdateRequirements(12, ItemRarity.Rare);
            cannonball.UpdateStacking(20, 3);
            cannonball.UpdateSpecialEffects(
                "{\"impactEffect\": \"dark_explosion\", \"trailEffect\": \"shadow_trail\", \"lifeDrain\": 20, \"curseEffect\": 5}");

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
        
        public void UpdateStats(int baseDamage, float rangeBonus, float accuracyBonus, float criticalBonus, float criticalMultiplierBonus)
        {
            BaseDamage = baseDamage;
            RangeBonus = rangeBonus;
            AccuracyBonus = accuracyBonus;
            CriticalChanceBonus = criticalBonus;
            CriticalHitMultiplierBonus = criticalMultiplierBonus;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Bu gülle tipinin savaş bonuslarını bir DTO olarak döndürür. (DOLDURULDU)
        /// </summary>
        public CannonballBonuses GetBonuses()
        {
            return new CannonballBonuses
            {
                DamageBonus = this.BaseDamage,
                RangeBonus = this.RangeBonus,
                AccuracyBonus = this.AccuracyBonus,
                CriticalChanceBonus = this.CriticalChanceBonus,
                CriticalMultiplierBonus = this.CriticalHitMultiplierBonus
            };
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
                CriticalChanceBonus,
            };
        }

        #endregion
    }
}