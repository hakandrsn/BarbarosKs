using System.ComponentModel.DataAnnotations;
using BarbarosKs.core.Enums;

namespace BarbarosKs.core.Entities;

public class Item
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; }
        
    public string Description { get; set; }

    public ItemCategory Category { get; set; }
    public EquipmentSlotType? EquipmentSlot { get; set; } // Sadece ekipmansa dolu olacak
        
    public int RequiredLevel { get; set; } = 1;
        
    public int Weight { get; set; } = 1; // Kilogram cinsinden ağırlık (kargo kapasitesi hesabı için)

    public int Value { get; set; } = 0; // Altın cinsinden değeri

    public ItemRarity Rarity { get; set; } = ItemRarity.Common; // Nadirlik derecesi

    // Bu item'ın verdiği bonuslar (JSON olarak saklanabilir)
    // Örnek: {"AttackPower": 5, "Armor": 2.5}
    public string StatBonusesJson { get; set; }
}