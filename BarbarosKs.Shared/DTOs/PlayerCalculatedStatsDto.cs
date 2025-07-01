using System;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Redis'de saklanan hesaplanmış oyuncu stat'ları
    /// </summary>
    public class PlayerCalculatedStatsDto
    {
        public Guid PlayerId { get; set; }
        public Guid ShipId { get; set; }
        public DateTime LastCalculated { get; set; }
        
        // Combat Stats
        public float AttackPower { get; set; }
        public float AttackRate { get; set; } // Hesaplanmış saldırı hızı (saniye cinsinden ateş aralığı)
        public float Armor { get; set; }
        public float Cooldown { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float CannonPower { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitDamage { get; set; }
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }
        public float DodgeChance { get; set; }
        
        // Healing Stats
        public float HealingPower { get; set; }
        public float HealingCannonPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }
        
        // Other Stats
        public int MaxHull { get; set; }
        public int MaxVigor { get; set; }
        public int TradeCapacity { get; set; }
        public float ExplorationRange { get; set; }
    }
} 