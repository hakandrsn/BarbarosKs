using System;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Modern MMO Ship Stats DTO - Real-time ship statistics
    /// GameServer ShipStatsManager ile Unity Client arasında sync için
    /// </summary>
    public class ShipStatsDto
    {
        public Guid ShipId { get; set; } = Guid.Empty;
        public DateTime LastCalculated { get; set; } = DateTime.UtcNow;

        // Ana istatistikler - Real-time calculated
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float CannonPower { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitDamage { get; set; }
        
        // Healing stats (future expansion)
        public float HealingPower { get; set; }
        public float HealingCannonPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }
        
        // Bonus breakdown - Shows where stats come from
        public StatsBonusDto CrewBonuses { get; set; } = new StatsBonusDto();
        public StatsBonusDto EquipmentBonuses { get; set; } = new StatsBonusDto();
        public StatsBonusDto CannonballBonuses { get; set; } = new StatsBonusDto();
    }

    /// <summary>
    /// Stats bonus breakdown DTO - Shows bonus sources
    /// </summary>
    public class StatsBonusDto
    {
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float CannonPower { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitDamage { get; set; }
        
        public StatsBonusDto()
        {
            // Initialize all to 0
        }
    }

    /// <summary>
    /// Real-time ship stats request DTO
    /// </summary>
    public class StatsRequestDto
    {
        public Guid ShipId { get; set; }
        public bool ForceRefresh { get; set; } = false;
        public DateTime RequestTime { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Stats update notification DTO
    /// </summary>
    public class StatsUpdateNotificationDto
    {
        public Guid ShipId { get; set; }
        public ShipStatsDto NewStats { get; set; } = new ShipStatsDto();
        public ShipStatsDto? PreviousStats { get; set; }
        public string UpdateReason { get; set; } = string.Empty;
        public DateTime UpdateTime { get; set; } = DateTime.UtcNow;
    }
} 