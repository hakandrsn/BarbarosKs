using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.core.Enums;

namespace BarbarosKs.Domain.Entities;

public class EquipmentSlot
{
    [Key] public Guid Id { get; set; } = Guid.NewGuid();

    [Required] public Guid ShipId { get; init; }
    [ForeignKey(nameof(ShipId))] public Ship Ship { get; set; }

    [Required] public EquipmentSlotType SlotType { get; set; }

    public int? ItemId { get; set; }
    [ForeignKey(nameof(ItemId))] public Item? Item { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}