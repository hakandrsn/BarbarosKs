using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

public class ItemLog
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
    [MaxLength(100)]
    public string Source { get; set; } = string.Empty; // e.g., "BattleReward", "Pickup", "Admin"

    [MaxLength(500)]
    public string? Reason { get; set; } // e.g., "Battle ID: 123", "Found in chest"

    [Required]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
