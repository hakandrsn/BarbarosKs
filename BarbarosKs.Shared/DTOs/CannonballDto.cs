using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class CannonballDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IconName { get; set; } = string.Empty;
        public int BaseDamage { get; set; }
        public float RangeBonus { get; set; }
        public float CriticalChanceBonus { get; set; }
        public int PurchasePrice { get; set; }
        public int SellPrice { get; set; }
        public int RequiredLevel { get; set; }
        public string Rarity { get; set; } = string.Empty; // Enum'ı string olarak göndermek en kolayıdır
        public int MaxStackSize { get; set; }
        public int Weight { get; set; }
        public string SpecialEffectsJson { get; set; } = "{}";
    }

    /// <summary>
    /// Ship'in cannonball envanteri DTO'su
    /// </summary>
    public class ShipCannonballInventoryDto
    {
        public int CannonballCode { get; set; } // Hangi gülle tipi olduğu
        public int Quantity { get; set; } // Kaç tane olduğu
    }

    public class CannonballBonuses
    {
        /// <summary>
        /// Güllenin temel hasarı. Geminin saldırı gücüne eklenir.
        /// </summary>
        public int DamageBonus { get; set; }

        /// <summary>
        /// Güllenin menzil bonusu.
        /// </summary>
        public float RangeBonus { get; set; }

        /// <summary>
        /// Güllenin isabet oranı bonusu.
        /// </summary>
        public float AccuracyBonus { get; set; }

        /// <summary>
        /// Güllenin kritik vuruş şansı bonusu.
        /// </summary>
        public float CriticalChanceBonus { get; set; }

        /// <summary>
        /// Güllenin kritik vuruş çarpanına eklediği bonus.
        /// </summary>
        public float CriticalMultiplierBonus { get; set; }
    }
    
    public class ChangeCannonballRequestDto
    {
        public Guid ShipId { get; set; }
        public int NewCannonballCode { get; set; }
    }
    public class PurchaseCannonballRequestDto
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
    }

    public class SetActiveCannonballRequestDto
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
    }

    public class CreateCannonballTypeRequestDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int BaseDamage { get; set; } = 50;
        public float RangeBonus { get; set; } = 0f;
        public float AccuracyBonus { get; set; } = 0f;
        public float CriticalChanceBonus { get; set; } = 0f;
        public float SpeedMultiplier { get; set; } = 1f;
        public int PurchasePrice { get; set; } = 100;
        public int SellPrice { get; set; } = 50;
        public int RequiredLevel { get; set; } = 1;
        public ItemRarity Rarity { get; set; } = ItemRarity.Common;
        public int MaxStackSize { get; set; } = 100;
        public int Weight { get; set; } = 2;
        public string SpecialEffectsJson { get; set; } = "{}";
    }
}