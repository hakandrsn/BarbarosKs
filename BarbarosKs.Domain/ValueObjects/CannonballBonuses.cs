using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.ValueObjects
{
    /// <summary>
    /// Gülle tiplerinin sağladığı bonusları temsil eder
    /// </summary>
    [NotMapped]
    public class CannonballBonuses
    {
        public int DamageBonus { get; set; } = 0;
        public float RangeBonus { get; set; } = 0f;
        public float AccuracyBonus { get; set; } = 0f;
        public float CriticalChanceBonus { get; set; } = 0f;
        public string CannonballType { get; set; } = string.Empty;
        public int RemainingCount { get; set; } = 0;
        public float Cooldown { get; set; } = 0f;
        
        // Factory method - Empty bonuses
        public static CannonballBonuses CreateEmpty()
        {
            return new CannonballBonuses();
        }
    }
} 