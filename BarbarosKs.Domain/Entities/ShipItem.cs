using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities;

public class ShipItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ShipId { get; set; }

    [ForeignKey(nameof(ShipId))]
    public Ship Ship { get; set; } = null!;

    [Required]
    public int ItemCode { get; set; }

    [ForeignKey(nameof(ItemCode))]
    public Item Item { get; set; } = null!;

    [Required]
    public int Quantity { get; set; }

    [Required]
    public ItemLocation Location { get; set; } // Hold, Equipped, AmmoSlot, Bank

    public int SlotIndex { get; set; } // UI Grid index (0, 1, 2...) for Hold/Bank

    public EquipmentSlotType? EquippedSlot { get; set; } // If Location == Equipped

    [Column(TypeName = "jsonb")]
    public string? DynamicData { get; set; } // JSONB: Durability, Expiration, Locks, etc.

    public void AddQuantity(int amount)
    {
        if (amount < 0) throw new ArgumentException("Amount must be positive", nameof(amount));
        Quantity += amount;
    }

    public void RemoveQuantity(int amount)
    {
        if (amount < 0) throw new ArgumentException("Amount must be positive", nameof(amount));
        Quantity = Math.Max(0, Quantity - amount);
    }

    public void SetQuantity(int amount)
    {
        if (amount < 0) amount = 0;
        Quantity = amount;
    }

    public void SetQuantity(int amount, int maxStackSize)
    {
        if (amount < 0) amount = 0;
        Quantity = Math.Min(amount, maxStackSize);
    }
}
