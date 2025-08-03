using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Item DTO'su - Entity'den dönüştürülmüş item verisi
    /// </summary>
    public class ItemDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ItemType Type { get; set; }
        
        // --- GÖRSEL ÖZELLİKLER ---
        public string? Icon { get; set; }
        public string? Sprite { get; set; }
        
        // --- TEMEL ÖZELLİKLER ---
        public int RequiredLevel { get; set; } = 1;
        public int Weight { get; set; } = 1;
        public int MaxStackSize { get; set; } = 1;
        public ItemRarity Rarity { get; set; } = ItemRarity.Common;
        
        // --- EKİPMAN ÖZELLİKLERİ ---
        public EquipmentSlotType? EquipmentSlot { get; set; }
        public int Durability { get; set; } = 100;
        public int MaxDurability { get; set; } = 100;
        
        // --- COMBAT STATS ---
        public float AttackPower { get; set; } = 0f;
        public float Armor { get; set; } = 0f;
        public float Speed { get; set; } = 0f;
        public float Maneuverability { get; set; } = 0f;
        public float HitRate { get; set; } = 0f;
        public float CriticalHitChance { get; set; } = 0f;
        public float CriticalHitMultiplier { get; set; } = 0f;
        public float Cooldown { get; set; } = 0f;
        
        // --- EKONOMİ ÖZELLİKLERİ ---
        public bool IsTradable { get; set; } = true;
        public bool IsUnique { get; set; } = false;
        public bool IsQuestItem { get; set; } = false;
        public int VendorSellPrice { get; set; } = 0;
        public int VendorBuyPrice { get; set; } = 0;
        
        // --- TÜKETİLEBİLİR ÖZELLİKLER ---
        public bool IsConsumable { get; set; } = false;
        public int CooldownSeconds { get; set; } = 0;
        public int UsageLimit { get; set; } = -1;
        
        // --- ZAMAN ÖZELLİKLERİ ---
        public DateTime? ExpirationDate { get; set; }
        
        // --- ÖZEL ÖZELLİKLER ---
        public string? PropertiesJson { get; set; }
        
        // --- META VERİLER ---
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; } = true;
        
        // --- COMPUTED PROPERTIES ---
        public bool HasExpiration => ExpirationDate.HasValue;
        public bool IsExpired => HasExpiration && ExpirationDate < DateTime.UtcNow;
        public bool IsStackable => MaxStackSize > 1;
        public bool IsEquipment => EquipmentSlot.HasValue;
        public bool IsBroken => IsEquipment && Durability <= 0;
        public float DurabilityPercentage => MaxDurability > 0 ? (float)Durability / MaxDurability * 100f : 100f;
    }

    /// <summary>
    /// Aktif cannonball değiştirme isteği DTO'su
    /// </summary>
    public class SetActiveCannonballRequest
    {
        /// <summary>
        /// Aktif yapılacak cannonball'ın item code'u
        /// </summary>
        public string CannonballTypeCode { get; set; } = string.Empty;
    }
}