using System;

namespace BarbarosKs.Shared.DTOs.stats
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

        // Healing stats
        public float HealingPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        // Bonus breakdown
        public StatsBonusDto CrewBonuses { get; set; } = new StatsBonusDto();
        public StatsBonusDto EquipmentBonuses { get; set; } = new StatsBonusDto();
        public StatsBonusDto CannonballBonuses { get; set; } = new StatsBonusDto();
    }
}