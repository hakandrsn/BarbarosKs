using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.core.Entities;

public class ShipLog
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ShipId { get; set; }

    [ForeignKey(nameof(ShipId))]
    public Ship Ship { get; set; }

    [Required]
    [MaxLength(500)]
    public string Message { get; set; }

    [Required]
    public DateTime Timestamp { get; set; }
}