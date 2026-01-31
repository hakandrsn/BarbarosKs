namespace BarbarosKs.Domain.ValueObjects
{
    public class ShipBaseStats
    {
        // Temel Statlar
        public int MaxHull { get; set; }
        public int MaxVigor { get; set; }
        public float AttackPower { get; set; }
        public float Speed { get; set; }
        public float Armor { get; set; }
        public float Maneuverability { get; set; }
        public float Cooldown { get; set; }
        public float Range { get; set; } // Eklendi

        // Savaş Şansı
        public float HitRate { get; set; } // Eklendi
        public float CriticalHitChance { get; set; } // Eklendi
        public float CriticalHitMultiplier { get; set; } // Eklendi
        public float DodgeChance { get; set; } // Eklendi

        // Yetenek (Skill)
        public float SkillPower { get; set; } // Eklendi
        public float SkillCooldownReduction { get; set; } // Eklendi

        // İyileştirme (Healing)
        public float HealingPower { get; set; } // Eklendi
        public float HealingHitRate { get; set; } // Eklendi
        public float HealingCriticalChance { get; set; } // Eklendi
        public float HealingCriticalMultiplier { get; set; } // Eklendi
        public float HealingRange { get; set; } // Eklendi

        // Keşif ve Ticaret
        public int TradeCapacity { get; set; }
        public float ExplorationRange { get; set; } // Eklendi
    }
}