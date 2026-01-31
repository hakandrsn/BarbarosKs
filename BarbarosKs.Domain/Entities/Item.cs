using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Domain.Entities
{
    [Table("Items")]
    public class Item
    {
        // 1. EF CORE İÇİN BOŞ CONSTRUCTOR (ZORUNLU)
        // EF Core veritabanından veri çekerken bunu kullanır.
        private Item() { }

        // 2. YENİ EŞYA OLUŞTURMAK İÇİN SADE CONSTRUCTOR
        // Sadece zorunlu alanları istiyoruz. Diğerlerini varsayılan atıyoruz.
        public Item(int code, string name, ItemType type)
        {
            Code = code;
            Name = name;
            Type = type;
            
            // Varsayılan Değerler
            Description = string.Empty;
            PropertiesJson = "{}";
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
            
            // Ekonomi & Envanter Varsayılanları
            MaxStackSize = 1;
            Weight = 0;
            RequiredLevel = 1;
            IsTradable = true;
            Rarity = ItemRarity.Common;
            
            // Görsel
            IconName = string.Empty;
        }

        // --- PROPERTIES ---

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)] // ID'yi biz veriyoruz (120001)
        public int Code { get; private set; }

        [Required, MaxLength(100)] 
        public string Name { get; private set; } = string.Empty;

        [MaxLength(500)] 
        public string Description { get; set; } = string.Empty;

        public ItemType Type { get; private set; }
        
        public ItemRarity Rarity { get; set; } = ItemRarity.Common;

        // --- Ekonomi & Pazar ---
        public int BuyPrice { get; set; }
        public int SellPrice { get; set; }
        public bool IsTradable { get; set; } = true;
        
        // --- Envanter ---
        public int MaxStackSize { get; set; } = 1;
        public int Weight { get; set; } = 0;
        public int RequiredLevel { get; set; } = 1;

        // --- Görsel Referans ---
        [MaxLength(100)]
        public string IconName { get; set; } = string.Empty;

        // --- ÖZEL VERİLER (JSON) ---
        [Column(TypeName = "jsonb")] 
        public string PropertiesJson { get; set; } = "{}";

        // --- Meta ---
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; set; }
        
        // --- Yardımcı Metodlar ---
        public void UpdateInfo(string description, string iconName)
        {
            Description = description;
            IconName = iconName;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}