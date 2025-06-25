using System.ComponentModel.DataAnnotations;

namespace BarbarosKs.core.Entities;

public class Player
{
    public Guid Id { get; set; } = Guid.NewGuid(); // Benzersiz ID

    [Required]
    [MaxLength(50)]
    [MinLength(5)]
    public string Username { get; set; }

    [Required]
    public string HashedPassword { get; set; }

    public int Level { get; set; } = 1;
    public int Experience { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}