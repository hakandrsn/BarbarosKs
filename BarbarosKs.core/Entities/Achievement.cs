using System.ComponentModel.DataAnnotations;

namespace BarbarosKs.core.Entities;

public class Achievement
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; }

    [MaxLength(255)]
    public string? IconUrl { get; set; }

    public int ExperienceReward { get; set; } = 0;
    public int PearlsReward { get; set; } = 0;
    public int ArtifactsReward { get; set; } = 0;

    public ICollection<PlayerAchievement> Players { get; set; } = new List<PlayerAchievement>();
}