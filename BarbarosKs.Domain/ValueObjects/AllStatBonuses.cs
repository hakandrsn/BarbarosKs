
namespace BarbarosKs.Domain.ValueObjects
{
    public class AllStatBonuses
    {
        public StatBonus AttackPower { get; set; }
        public StatBonus AttackRate { get; set; }
        public StatBonus Armor { get; set; }
        public StatBonus Speed { get; set; }
        public StatBonus MaxHull { get; set; }
        public StatBonus MaxVigor { get; set; }
        public StatBonus HitRate { get; set; }
        public StatBonus CriticalHitChance { get; set; }
        public StatBonus CriticalHitMultiplier { get; set; }
        public StatBonus Cooldown { get; set; }
        public StatBonus Range { get; set; }
        public StatBonus Maneuverability { get; set; }
        
        // Skill
        public StatBonus SkillPower { get; set; }
        public StatBonus SkillCooldownReduction { get; set; }
        public StatBonus DodgeChance { get; set; }

        // Healing
        public StatBonus HealingPower { get; set; }
        public StatBonus HealingHitRate { get; set; }
        public StatBonus HealingCriticalChance { get; set; }
        public StatBonus HealingCriticalMultiplier { get; set; }
        public StatBonus HealingRange { get; set; }
        
        // Utility
        public StatBonus TradeCapacity { get; set; }
        public StatBonus ExplorationRange { get; set; }
    }
}
