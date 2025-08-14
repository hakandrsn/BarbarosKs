using System;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipStatsMetrics
    {
        public Guid ShipId { get; set; }
        public int TotalCalculations { get; set; }
        public long TotalCalculationTime { get; set; }
        public long LastCalculationTime { get; set; }
        public long AverageCalculationTime { get; set; }
    }

    public class StatsBonusDto
    {
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }
        public float Cooldown { get; set; }
        public float Range { get; set; }

        // Skill & defense
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }
        public float DodgeChance { get; set; }

        // Healing bonuses
        public float HealingPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        // Resource & economy
        public float MaxHull { get; set; }
        public float MaxVigor { get; set; }
        public float TradeCapacity { get; set; }
        public float ExplorationRange { get; set; }
    }

    public class ShipStatsDto
    {
        public Guid ShipId { get; set; }
        public DateTime LastCalculated { get; set; }

        // Final stats
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }

        public float Cooldown { get; set; }
        public float Range { get; set; }

        // Resources & economy
        public int MaxHull { get; set; }
        public int MaxVigor { get; set; }
        public int CurrentHull { get; set; }
        public int CurrentVigor { get; set; }
        public int TradeCapacity { get; set; }
        public float ExplorationRange { get; set; }

        // Skill & defense
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }
        public float DodgeChance { get; set; }

        // Healing stats
        public float HealingPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        // Bonus breakdown
        public StatsBonusDto CrewBonuses { get; set; } = new StatsBonusDto();
        public StatsBonusDto EquipmentBonuses { get; set; } = new StatsBonusDto();
    }
}