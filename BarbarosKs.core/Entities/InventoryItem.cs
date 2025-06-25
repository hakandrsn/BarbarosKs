using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.core.Entities;

public class InventoryItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ShipId { get; set; } // Hangi geminin envanterinde
    [ForeignKey(nameof(ShipId))]
    public Ship Ship { get; set; }

    [Required]
    public int ItemId { get; set; } // Hangi item şablonu
    [ForeignKey(nameof(ItemId))]
    public Item Item { get; set; }

    [Required]
    public int Quantity { get; set; } // Kaç adet var
}