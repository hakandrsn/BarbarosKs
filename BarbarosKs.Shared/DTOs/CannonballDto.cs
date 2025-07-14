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

    /// <summary>
    /// Cannonball satın alma isteği DTO'su
    /// </summary>
    public class PurchaseCannonballRequestDto
    {
        public int CannonballTypeId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    /// <summary>
    /// Aktif cannonball değiştirme isteği DTO'su
    /// </summary>
    public class SetActiveCannonballRequestDto
    {
        public int CannonballTypeId { get; set; }
    }

    /// <summary>
    /// Cannonball oluşturma/güncelleme isteği DTO'su (Admin)
    /// </summary>
    public class CreateCannonballTypeRequestDto
    {
        public int Code { get; set; } // Unity prefab code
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