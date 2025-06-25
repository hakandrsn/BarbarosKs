using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.core.Entities;

public class PlayerAchievement
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid PlayerId { get; set; }

    [ForeignKey(nameof(PlayerId))]
    public Player Player { get; set; }

    [Required]
    public int AchievementId { get; set; }

    [ForeignKey(nameof(AchievementId))]
    public Achievement Achievement { get; set; }

    [Required]
    public DateTime UnlockedAt { get; set; }
}