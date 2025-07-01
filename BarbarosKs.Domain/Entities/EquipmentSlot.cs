using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.Domain.Enums;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities;

public class EquipmentSlot
{
    [Key] public Guid Id { get;private set; } = Guid.NewGuid();

    [Required] public Guid ShipId { get; private set; }
    [ForeignKey(nameof(ShipId))] public Ship Ship { get; private set; } = null!;

    [Required] public int ItemId { get; private set; }
    [ForeignKey(nameof(ItemId))] public Item Item { get; private set; } = null!;

    [Required] public EquipmentSlotType SlotType { get; private set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}