namespace BarbarosKs.Domain.ValueObjects
{
    public class ShipStats
    {
        // Temel Savaş Statları
        public float AttackPower { get; set; }
        public float Speed { get; set; }
        public float Armor { get; set; }
        public int MaxHull { get; set; } // int in Ship.cs
        public int MaxVigor { get; set; } // int in Ship.cs
        
        // Atış Statları
        public float Cooldown { get; set; } // Renamed from ReloadTime
        public float Range { get; set; }
        public float HitRate { get; set; } // Renamed from Accuracy 
        
        // Kritik
        public float CriticalHitChance { get; set; } // Renamed from CriticalChance
        public float CriticalHitMultiplier { get; set; }
        
        // Manevra
        public float Maneuverability { get; set; }
        public float TurnSpeed { get; set; } // Optional
        public float DodgeChance { get; set; } // Added

        // Cannonball Bonuses
        public float CannonballDamage { get; set; }
        public float CannonballRangeBonus { get; set; }
        public float CannonballAccuracyBonus { get; set; }
        public float CannonballCriticalBonus { get; set; }

        // Skill Stats
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }

        // Healing Stats
        public float HealingPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        // Utility
        public int TradeCapacity { get; set; }
        public float ExplorationRange { get; set; }
        public float BaseHitChance { get; set; }

        public ShipStats()
        {
            // Defaults
            CriticalHitMultiplier = 1.5f;
            HitRate = 1.0f;
            BaseHitChance = 80f;
        }
    }
}