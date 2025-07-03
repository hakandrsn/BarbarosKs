using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Cannonball tipi DTO'su
    /// </summary>
    public class CannonballTypeDto
    {
        public int Id { get; set; }
        public int Code { get; set; } // Unity prefab eşleştirme için unique code
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        
        // Unity Prefab Bilgileri (Code'dan otomatik)
        public string PrefabPath { get; set; } = string.Empty;
        public string ProjectilePrefabPath { get; set; } = string.Empty;
        public string IconPath { get; set; } = string.Empty;
        
        // Combat Stats
        public int BaseDamage { get; set; } = 50;
        public float RangeBonus { get; set; } = 0f;
        public float AccuracyBonus { get; set; } = 0f;
        public float CriticalChanceBonus { get; set; } = 0f;
        public float SpeedMultiplier { get; set; } = 1f;
        
        // Economics
        public int PurchasePrice { get; set; } = 100;
        public int SellPrice { get; set; } = 50;
        
        // Requirements
        public int RequiredLevel { get; set; } = 1;
        public ItemRarity Rarity { get; set; } = ItemRarity.Common;
        
        // Stacking
        public int MaxStackSize { get; set; } = 100;
        public int Weight { get; set; } = 2;
        
        // Special Effects
        public string SpecialEffectsJson { get; set; } = "{}";
        
        // Metadata
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        // Computed Properties
        public string Category => ItemCategoryCode.GetCategoryName(Code);
    }

    /// <summary>
    /// Oyuncunun sahip olduğu gülle verisi DTO'su
    /// </summary>
    public class PlayerCannonballDto
    {
        public Guid Id { get; set; }
        public Guid PlayerId { get; set; }
        public int CannonballTypeId { get; set; }
        public int Quantity { get; set; } = 0;
        public bool IsEquipped { get; set; } = false;
        public DateTime AcquiredAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        // Navigation Property - Gülle tipi bilgileri
        public CannonballTypeDto? CannonballType { get; set; }
        
        // Computed Properties
        public string Name => CannonballType?.Name ?? "Unknown";
        public string Description => CannonballType?.Description ?? "";
        public int BaseDamage => CannonballType?.BaseDamage ?? 0;
        public int PurchasePrice => CannonballType?.PurchasePrice ?? 0;
        public int Code => CannonballType?.Code ?? 0;
        public bool HasCannonballs => Quantity > 0;
        public bool CanEquip => HasCannonballs && !IsEquipped;
        
        // Unity Integration
        public string PrefabPath => CannonballType?.PrefabPath ?? "";
        public string ProjectilePrefabPath => CannonballType?.ProjectilePrefabPath ?? "";
        public string IconPath => CannonballType?.IconPath ?? "";
    }

    /// <summary>
    /// Ship'in cannonball envanteri DTO'su
    /// </summary>
    public class ShipCannonballInventoryDto
    {
        public Guid Id { get; set; }
        public Guid ShipId { get; set; }
        public int CannonballTypeId { get; set; }
        public int Quantity { get; set; } = 0;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        // Navigation Property
        public CannonballTypeDto? CannonballType { get; set; }
        
        // Computed Properties
        public bool HasCannonballs => Quantity > 0;
        public bool IsFull => CannonballType != null && Quantity >= CannonballType.MaxStackSize;
        public int AvailableSpace => CannonballType?.MaxStackSize - Quantity ?? 0;
        public int Code => CannonballType?.Code ?? 0; // Unity için code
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

    /// <summary>
    /// Network için hafif cannonball data (sadece gerekli bilgiler)
    /// </summary>
    public class CannonballNetworkDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public int BaseDamage { get; set; }
        public float RangeBonus { get; set; }
        public float AccuracyBonus { get; set; }
        public float CriticalChanceBonus { get; set; }
        public string PrefabPath { get; set; } = string.Empty;
        public string ProjectilePrefabPath { get; set; } = string.Empty;
        public string IconPath { get; set; } = string.Empty;
    }
} 