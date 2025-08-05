using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    
    public class CannonballTypeDto
    {
        public int Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string IconName { get; set; }
        public int BaseDamage { get; set; }
        public float RangeBonus { get; set; }
        public float CriticalChanceBonus { get; set; }
        public float SpeedMultiplier { get; set; }
        public int PurchasePrice { get; set; }
        public int SellPrice { get; set; }
        public int RequiredLevel { get; set; }
        public string Rarity { get; set; } // Enum'ı string olarak göndermek en kolayıdır
        public int MaxStackSize { get; set; }
        public int Weight { get; set; }
        public string SpecialEffectsJson { get; set; }
    }
    /// <summary>
    /// Ship'in cannonball envanteri DTO'su
    /// </summary>
    public class ShipCannonballInventoryDto
    {
        public int CannonballCode { get; set; } // Hangi gülle tipi olduğu
        public int Quantity { get; set; }       // Kaç tane olduğu
    }


} 