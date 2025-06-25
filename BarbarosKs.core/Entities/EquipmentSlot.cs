using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.core.Enums;

namespace BarbarosKs.core.Entities;

public class EquipmentSlot
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ShipId { get; set; } // Hangi gemiye ait
    [ForeignKey(nameof(ShipId))]
    public Ship Ship { get; set; }
        
    [Required]
    public int ItemId { get; set; } // Hangi item şablonu takılı
    [ForeignKey(nameof(ItemId))]
    public Item Item { get; set; }

    [Required]
    public EquipmentSlotType SlotType { get; set; } // Hangi yuvaya takılı
}