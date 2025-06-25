using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.core.Enums;

namespace BarbarosKs.core.Entities;

public class ShipCrew
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ShipId { get; set; }

    [ForeignKey(nameof(ShipId))]
    public Ship Ship { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; }

    [Required]
    public CrewRole Role { get; set; }

    public int Level { get; set; } = 1;
    public int Experience { get; set; } = 0;

    // Mürettebat bonus değerleri (JSON olarak saklanabilir)
    // Örnek: {"Firepower": 5, "Speed": 2}
    public string BonusValuesJson { get; set; }

    public DateTime HiredAt { get; set; } = DateTime.UtcNow;
    public int Salary { get; set; } // Ödenen maaş
    public int Loyalty { get; set; } = 50; // Sadakat (0-100)
}
