using System;
using System;

namespace BarbarosKs.Shared.DTOs
{
    public class AchievementDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? IconUrl { get; set; }
        public DateTime UnlockedAt { get; set; }
    }
}