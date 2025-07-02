using System;
using System.ComponentModel.DataAnnotations;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Item oluşturma için kullanılan request DTO
    /// </summary>
    public class CreateItemRequestDto
    {
        [Required(ErrorMessage = "Item adı gereklidir")]
        [StringLength(100, ErrorMessage = "Item adı maksimum 100 karakter olmalıdır")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açıklama gereklidir")]
        [StringLength(500, ErrorMessage = "Açıklama maksimum 500 karakter olmalıdır")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Item tipi gereklidir")]
        public ItemType Type { get; set; }

        // --- GÖRSEL ÖZELLİKLER ---
        [StringLength(200)]
        public string? Icon { get; set; }

        [StringLength(200)]
        public string? Sprite { get; set; }

        // --- TEMEL ÖZELLİKLER ---
        [Range(1, 100, ErrorMessage = "Gereken seviye 1-100 arasında olmalıdır")]
        public int RequiredLevel { get; set; } = 1;

        [Range(1, 10000, ErrorMessage = "Ağırlık 1-10000 arasında olmalıdır")]
        public int Weight { get; set; } = 1;

        [Range(1, 1000, ErrorMessage = "Maksimum yığın boyutu 1-1000 arasında olmalıdır")]
        public int MaxStackSize { get; set; } = 1;

        public ItemRarity Rarity { get; set; } = ItemRarity.Common;

        // --- EKİPMAN ÖZELLİKLERİ ---
        public EquipmentSlotType? EquipmentSlot { get; set; }

        [Range(0, 10000, ErrorMessage = "Dayanıklılık 0-10000 arasında olmalıdır")]
        public int Durability { get; set; } = 100;

        [Range(1, 10000, ErrorMessage = "Maksimum dayanıklılık 1-10000 arasında olmalıdır")]
        public int MaxDurability { get; set; } = 100;

        // --- EKONOMİ ÖZELLİKLERİ ---
        public bool IsTradable { get; set; } = true;
        public bool IsUnique { get; set; } = false;
        public bool IsQuestItem { get; set; } = false;

        [Range(0, int.MaxValue, ErrorMessage = "Satış fiyatı negatif olamaz")]
        public int VendorSellPrice { get; set; } = 0;

        [Range(0, int.MaxValue, ErrorMessage = "Alış fiyatı negatif olamaz")]
        public int VendorBuyPrice { get; set; } = 0;

        // --- TÜKETİLEBİLİR ÖZELLİKLER ---
        public bool IsConsumable { get; set; } = false;

        [Range(0, 86400, ErrorMessage = "Cooldown 0-86400 saniye arasında olmalıdır")]
        public int CooldownSeconds { get; set; } = 0;

        public int UsageLimit { get; set; } = -1;

        // --- ZAMAN ÖZELLİKLERİ ---
        public DateTime? ExpirationDate { get; set; }

        // --- ÖZEL ÖZELLİKLER ---
        [StringLength(2000, ErrorMessage = "Properties JSON maksimum 2000 karakter olmalıdır")]
        public string? PropertiesJson { get; set; }
    }
} 