using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.ValueObjects
{
    /// <summary>
    /// Ekipman itemlarının sağladığı stat bonuslarını tanımlar
    /// </summary>
    [NotMapped]
    public class ItemProperties
    {
        // SAVAŞ STATLARı - FLAT BONUSLAR
        public float AttackPowerFlat { get; set; } = 0f;
        public float AttackRateFlat { get; set; } = 0f; // Saniye azaltma/artırma
        public float RangeFlat { get; set; } = 0f;
        public float CooldownFlat { get; set; } = 0f;
        public float ArmorFlat { get; set; } = 0f;
        public float SpeedFlat { get; set; } = 0f;
        public float ManeuverabilityFlat { get; set; } = 0f;
        public float CannonPowerFlat { get; set; } = 0f;
        public float HitRateFlat { get; set; } = 0f;
        public float CriticalHitChanceFlat { get; set; } = 0f;
        public float CriticalHitDamageFlat { get; set; } = 0f;
        public float SkillPowerFlat { get; set; } = 0f;
        public float SkillCooldownReductionFlat { get; set; } = 0f;
        public float DodgeChanceFlat { get; set; } = 0f;

        // SAVAŞ STATLARı - PERCENTAGE BONUSLAR
        public float AttackPowerPercent { get; set; } = 0f;
        public float AttackRatePercent { get; set; } = 0f; // Hız artış yüzdesi
        public float RangePercent { get; set; } = 0f;
        public float CooldownPercent { get; set; } = 0f;
        public float ArmorPercent { get; set; } = 0f;
        public float SpeedPercent { get; set; } = 0f;
        public float ManeuverabilityPercent { get; set; } = 0f;
        public float CannonPowerPercent { get; set; } = 0f;
        public float HitRatePercent { get; set; } = 0f;
        public float CriticalHitChancePercent { get; set; } = 0f;
        public float CriticalHitDamagePercent { get; set; } = 0f;
        public float SkillPowerPercent { get; set; } = 0f;
        public float SkillCooldownReductionPercent { get; set; } = 0f;
        public float DodgeChancePercent { get; set; } = 0f;

        // ŞİFA STATLARı - FLAT
        public float HealingPowerFlat { get; set; } = 0f;
        public float HealingCannonPowerFlat { get; set; } = 0f;
        public float HealingHitRateFlat { get; set; } = 0f;
        public float HealingCriticalChanceFlat { get; set; } = 0f;
        public float HealingCriticalMultiplierFlat { get; set; } = 0f;
        public float HealingRangeFlat { get; set; } = 0f;

        // ŞİFA STATLARı - PERCENTAGE
        public float HealingPowerPercent { get; set; } = 0f;
        public float HealingCannonPowerPercent { get; set; } = 0f;
        public float HealingHitRatePercent { get; set; } = 0f;
        public float HealingCriticalChancePercent { get; set; } = 0f;
        public float HealingCriticalMultiplierPercent { get; set; } = 0f;
        public float HealingRangePercent { get; set; } = 0f;

        // CAN VE VİGOR - FLAT
        public int MaxHullFlat { get; set; } = 0;
        public int MaxVigorFlat { get; set; } = 0;

        // CAN VE VİGOR - PERCENTAGE
        public float MaxHullPercent { get; set; } = 0f;
        public float MaxVigorPercent { get; set; } = 0f;

        // TİCARET VE KEŞİF - FLAT
        public int TradeCapacityFlat { get; set; } = 0;
        public float ExplorationRangeFlat { get; set; } = 0f;

        // TİCARET VE KEŞİF - PERCENTAGE
        public float TradeCapacityPercent { get; set; } = 0f;
        public float ExplorationRangePercent { get; set; } = 0f;

        // ÖZEL ÖZELLİKLER
        public bool IsTemporary { get; set; } = false; // Süreli eşya mı?
        public DateTime? ExpiryTime { get; set; } // Süre dolma zamanı
        public bool IsActive => !IsTemporary || (ExpiryTime.HasValue && ExpiryTime.Value > DateTime.UtcNow);

        // FACTORY METHODS
        public static ItemProperties CreateEmpty()
        {
            return new ItemProperties();
        }

        public static ItemProperties CreateFromJson(string json)
        {
            try
            {
                return System.Text.Json.JsonSerializer.Deserialize<ItemProperties>(json) ?? CreateEmpty();
            }
            catch
            {
                return CreateEmpty();
            }
        }

        // AllStatBonuses'a dönüştürür
        public AllStatBonuses ToStatBonuses()
        {
            return new AllStatBonuses
            {
                AttackPower = new StatBonus(AttackPowerFlat, AttackPowerPercent),
                AttackRate = new StatBonus(AttackRateFlat, AttackRatePercent),
                Range = new StatBonus(RangeFlat, RangePercent),
                Cooldown = new StatBonus(CooldownFlat, CooldownPercent),
                Armor = new StatBonus(ArmorFlat, ArmorPercent),
                Speed = new StatBonus(SpeedFlat, SpeedPercent),
                Maneuverability = new StatBonus(ManeuverabilityFlat, ManeuverabilityPercent),
                CannonPower = new StatBonus(CannonPowerFlat, CannonPowerPercent),
                HitRate = new StatBonus(HitRateFlat, HitRatePercent),
                CriticalHitChance = new StatBonus(CriticalHitChanceFlat, CriticalHitChancePercent),
                CriticalHitDamage = new StatBonus(CriticalHitDamageFlat, CriticalHitDamagePercent),
                SkillPower = new StatBonus(SkillPowerFlat, SkillPowerPercent),
                SkillCooldownReduction = new StatBonus(SkillCooldownReductionFlat, SkillCooldownReductionPercent),
                DodgeChance = new StatBonus(DodgeChanceFlat, DodgeChancePercent),
                HealingPower = new StatBonus(HealingPowerFlat, HealingPowerPercent),
                HealingCannonPower = new StatBonus(HealingCannonPowerFlat, HealingCannonPowerPercent),
                HealingHitRate = new StatBonus(HealingHitRateFlat, HealingHitRatePercent),
                HealingCriticalChance = new StatBonus(HealingCriticalChanceFlat, HealingCriticalChancePercent),
                HealingCriticalMultiplier = new StatBonus(HealingCriticalMultiplierFlat, HealingCriticalMultiplierPercent),
                HealingRange = new StatBonus(HealingRangeFlat, HealingRangePercent),
                MaxHull = new StatBonus(MaxHullFlat, MaxHullPercent),
                MaxVigor = new StatBonus(MaxVigorFlat, MaxVigorPercent),
                TradeCapacity = new StatBonus(TradeCapacityFlat, TradeCapacityPercent),
                ExplorationRange = new StatBonus(ExplorationRangeFlat, ExplorationRangePercent)
            };
        }

        // JSON serialize
        public string ToJson()
        {
            return System.Text.Json.JsonSerializer.Serialize(this);
        }
    }
}
