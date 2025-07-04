using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.ValueObjects
{
    /// <summary>
    /// Geminin tüm hesaplanmış istatistiklerini tutar
    /// Redis'te cache'lenecek ve GameServer'da kullanılacak
    /// </summary>
    [NotMapped]
    public class ShipStats
    {
        // SAVAŞ STATLARı
        public float AttackPower { get; set; }
        public float AttackRate { get; set; } // Saniye cinsinden ateş aralığı
        public float Range { get; set; }
        public float Cooldown { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float CannonPower { get; set; }
        public float HitRate { get; set; } // İsabet oranı
        public float CriticalHitChance { get; set; }
        public float CriticalHitDamage { get; set; }
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }
        public float DodgeChance { get; set; }

        // ŞİFA TOPU STATLARı
        public float HealingPower { get; set; }
        public float HealingCannonPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        // CAN VE VİGOR
        public int MaxHull { get; set; }
        public int MaxVigor { get; set; }

        // TİCARET VE KEŞİF
        public int TradeCapacity { get; set; }
        public float ExplorationRange { get; set; }

        // GÜLLE BONUSLARI
        public int CannonballDamage { get; set; }
        public float CannonballRangeBonus { get; set; }
        public float CannonballAccuracyBonus { get; set; }
        public float CannonballCriticalBonus { get; set; }

        // TOPLAM HASAR HESAPLAMA
        public float TotalDamage => (AttackPower * CannonPower) + CannonballDamage;

        // İSABET ŞANSI SİSTEMİ (%80 default)
        public float BaseHitChance { get; set; } = 80f;
        public float FinalHitChance => Math.Min(100f, BaseHitChance + HitRate + CannonballAccuracyBonus);

        // HASAR ARALIGI HESAPLAMA (±20% varyasyon)
        public (float Min, float Max) GetDamageRange()
        {
            var baseDamage = TotalDamage;
            var variation = baseDamage * 0.2f; // %20 varyasyon
            return (baseDamage - variation, baseDamage + variation);
        }

        // RASTGELE HASAR HESAPLAMA
        public float CalculateRandomDamage()
        {
            var (min, max) = GetDamageRange();
            return Random.Shared.Next((int)min, (int)max + 1);
        }

        // İSABET KONTROLÜ
        public bool RollHitChance()
        {
            return Random.Shared.NextSingle() * 100f <= FinalHitChance;
        }

        // KRİTİK KONTROL
        public bool RollCriticalHit()
        {
            var totalCritChance = CriticalHitChance + CannonballCriticalBonus;
            return Random.Shared.NextSingle() * 100f <= totalCritChance;
        }

        // FACTORY METHOD - Boş stats oluşturur
        public static ShipStats CreateEmpty()
        {
            return new ShipStats();
        }

        // COPY METHOD
        public ShipStats Copy()
        {
            return new ShipStats
            {
                AttackPower = AttackPower,
                AttackRate = AttackRate,
                Range = Range,
                Cooldown = Cooldown,
                Armor = Armor,
                Speed = Speed,
                Maneuverability = Maneuverability,
                CannonPower = CannonPower,
                HitRate = HitRate,
                CriticalHitChance = CriticalHitChance,
                CriticalHitDamage = CriticalHitDamage,
                SkillPower = SkillPower,
                SkillCooldownReduction = SkillCooldownReduction,
                DodgeChance = DodgeChance,
                HealingPower = HealingPower,
                HealingCannonPower = HealingCannonPower,
                HealingHitRate = HealingHitRate,
                HealingCriticalChance = HealingCriticalChance,
                HealingCriticalMultiplier = HealingCriticalMultiplier,
                HealingRange = HealingRange,
                MaxHull = MaxHull,
                MaxVigor = MaxVigor,
                TradeCapacity = TradeCapacity,
                ExplorationRange = ExplorationRange,
                CannonballDamage = CannonballDamage,
                CannonballRangeBonus = CannonballRangeBonus,
                CannonballAccuracyBonus = CannonballAccuracyBonus,
                CannonballCriticalBonus = CannonballCriticalBonus,
                BaseHitChance = BaseHitChance
            };
        }
    }

    /// <summary>
    /// Stat bonuslarını flat ve percentage olarak tutar
    /// </summary>
    [NotMapped]
    public class StatBonus
    {
        public float FlatBonus { get; set; } // +15 gibi
        public float PercentageBonus { get; set; } // %10 gibi

        public StatBonus(float flat = 0f, float percentage = 0f)
        {
            FlatBonus = flat;
            PercentageBonus = percentage;
        }

        // Bir base değere uygular: Base → Base + Flat → (Base + Flat) * (1 + Percentage/100)
        public float ApplyToBase(float baseValue)
        {
            var afterFlat = baseValue + FlatBonus;
            var afterPercentage = afterFlat * (1f + PercentageBonus / 100f);
            return afterPercentage;
        }

        // İki bonus'u toplar
        public static StatBonus operator +(StatBonus a, StatBonus b)
        {
            return new StatBonus(a.FlatBonus + b.FlatBonus, a.PercentageBonus + b.PercentageBonus);
        }
    }

    /// <summary>
    /// Tüm stat bonuslarını kategorize eder
    /// </summary>
    [NotMapped]
    public class AllStatBonuses
    {
        // SAVAŞ STATLARı
        public StatBonus AttackPower { get; set; } = new();
        public StatBonus AttackRate { get; set; } = new();
        public StatBonus Range { get; set; } = new();
        public StatBonus Cooldown { get; set; } = new();
        public StatBonus Armor { get; set; } = new();
        public StatBonus Speed { get; set; } = new();
        public StatBonus Maneuverability { get; set; } = new();
        public StatBonus CannonPower { get; set; } = new();
        public StatBonus HitRate { get; set; } = new();
        public StatBonus CriticalHitChance { get; set; } = new();
        public StatBonus CriticalHitDamage { get; set; } = new();
        public StatBonus SkillPower { get; set; } = new();
        public StatBonus SkillCooldownReduction { get; set; } = new();
        public StatBonus DodgeChance { get; set; } = new();

        // ŞİFA STATLARı
        public StatBonus HealingPower { get; set; } = new();
        public StatBonus HealingCannonPower { get; set; } = new();
        public StatBonus HealingHitRate { get; set; } = new();
        public StatBonus HealingCriticalChance { get; set; } = new();
        public StatBonus HealingCriticalMultiplier { get; set; } = new();
        public StatBonus HealingRange { get; set; } = new();

        // CAN VE VİGOR
        public StatBonus MaxHull { get; set; } = new();
        public StatBonus MaxVigor { get; set; } = new();

        // TİCARET VE KEŞİF
        public StatBonus TradeCapacity { get; set; } = new();
        public StatBonus ExplorationRange { get; set; } = new();

        // İki AllStatBonuses'ı toplar
        public static AllStatBonuses operator +(AllStatBonuses a, AllStatBonuses b)
        {
            return new AllStatBonuses
            {
                AttackPower = a.AttackPower + b.AttackPower,
                AttackRate = a.AttackRate + b.AttackRate,
                Range = a.Range + b.Range,
                Cooldown = a.Cooldown + b.Cooldown,
                Armor = a.Armor + b.Armor,
                Speed = a.Speed + b.Speed,
                Maneuverability = a.Maneuverability + b.Maneuverability,
                CannonPower = a.CannonPower + b.CannonPower,
                HitRate = a.HitRate + b.HitRate,
                CriticalHitChance = a.CriticalHitChance + b.CriticalHitChance,
                CriticalHitDamage = a.CriticalHitDamage + b.CriticalHitDamage,
                SkillPower = a.SkillPower + b.SkillPower,
                SkillCooldownReduction = a.SkillCooldownReduction + b.SkillCooldownReduction,
                DodgeChance = a.DodgeChance + b.DodgeChance,
                HealingPower = a.HealingPower + b.HealingPower,
                HealingCannonPower = a.HealingCannonPower + b.HealingCannonPower,
                HealingHitRate = a.HealingHitRate + b.HealingHitRate,
                HealingCriticalChance = a.HealingCriticalChance + b.HealingCriticalChance,
                HealingCriticalMultiplier = a.HealingCriticalMultiplier + b.HealingCriticalMultiplier,
                HealingRange = a.HealingRange + b.HealingRange,
                MaxHull = a.MaxHull + b.MaxHull,
                MaxVigor = a.MaxVigor + b.MaxVigor,
                TradeCapacity = a.TradeCapacity + b.TradeCapacity,
                ExplorationRange = a.ExplorationRange + b.ExplorationRange
            };
        }
    }
} 