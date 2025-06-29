using System.ComponentModel.DataAnnotations;
using BarbarosKs.core.Enums;

namespace BarbarosKs.Domain.Entities;

public class Item
{
    [Key] public int Id { get; set; }

    [Required] [MaxLength(100)] public string Name { get; set; }

    public string Description { get; set; }
    [Required] public ItemType Type { get; private set; }

    public EquipmentSlotType? EquipmentSlot { get; set; } // Sadece ekipmansa dolu olacak
    [Required] public int MaxStackSize { get; private set; } = 1; // Varsayılan olarak eşyalar yığınlanamaz.

    public int RequiredLevel { get; set; } = 1;

    public int Weight { get; set; } = 1; // Kilogram cinsinden ağırlık (kargo kapasitesi hesabı için)

    public bool IsTradable { get; private set; } // Pazarda satılabilir mi?
    public bool IsUnique { get; private set; } // Bu eşyadan sadece bir tane mi sahip olunabilir?
    public int VendorSellPrice { get; private set; } // NPC'ye satış fiyatı

    public ItemRarity Rarity { get; set; } = ItemRarity.Common; // Nadirlik derecesi

    /// <summary>
    /// Eşya tipine özel verileri (örn: Hasar, İyileştirme Miktarı) esnek bir şekilde saklamak için JSON alanı.
    /// </summary>
    public string? PropertiesJson { get; private set; }

}