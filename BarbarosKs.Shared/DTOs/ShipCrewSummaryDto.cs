using System.Collections.Generic;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipCrewSummaryDto
    {
        public int TotalActiveCrew { get; set; }
        public Dictionary<CrewRole, int> CrewCountByRole { get; set; } = new Dictionary<CrewRole, int>();
        public int TotalMonthlySalary { get; set; }
        public float AverageTier { get; set; }
        public float AverageEfficiency { get; set; }

        // Aggregate Bonuses
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }
        public float DodgeChance { get; set; }
        
        // Skill
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }

        // Healing
        public float HealingPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        public int MaxHull { get; set; }
        public int MaxVigor { get; set; } 
        public int TradeCapacity { get; set; } 
        public float Range { get; set; } // Combat Range
        public float ExplorationRange { get; set; }
        public float Cooldown { get; set; }
    }
}
