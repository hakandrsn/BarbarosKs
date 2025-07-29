using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities;

public class EquipmentSlot
{
    [Key] public Guid Id { get;private set; } = Guid.NewGuid();

    [Required] public Guid ShipId { get; private set; }
    [ForeignKey(nameof(ShipId))] public Ship Ship { get; private set; } = null!;

    [Required] public int ItemCode { get; private set; }
    [ForeignKey(nameof(ItemCode))] public Item Item { get; private set; } = null!;

    [Required] public EquipmentSlotType SlotType { get; private set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}