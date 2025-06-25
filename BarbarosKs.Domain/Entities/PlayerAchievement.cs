using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

public class PlayerAchievement
{
    [Key] public Guid Id { get; set; } = Guid.NewGuid();

    [Required] public Guid PlayerId { get; set; }
    [ForeignKey(nameof(PlayerId))] public Player Player { get; set; }

    [Required] [Column("AchievementId")] public int AchievementKey { get; set; }
    [ForeignKey(nameof(AchievementKey))] public Achievement Achievement { get; set; }

    public DateTime UnlockedAt { get; set; } = DateTime.UtcNow;
}