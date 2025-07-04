using System;
using System.Collections.Generic;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Crew bonusları ve toplam crew bilgileri için DTO
    /// Ship'in tüm crew'larının toplamı için kullanılır
    /// </summary>
    public class CrewDto
    {
        /// <summary>
        /// Toplam aktif crew sayısı
        /// </summary>
        public int TotalActiveCrew { get; set; } = 0;

        /// <summary>
        /// Role'lere göre crew sayıları
        /// </summary>
        public Dictionary<CrewRole, int> CrewCountByRole { get; set; } = new Dictionary<CrewRole, int>();

        /// <summary>
        /// Toplam aylık maaş
        /// </summary>
        public int TotalMonthlySalary { get; set; } = 0;

        /// <summary>
        /// Ortalama crew tier'ı
        /// </summary>
        public float AverageTier { get; set; } = 1.0f;

        /// <summary>
        /// Ortalama crew etkinliği (0.0 - 1.0)
        /// </summary>
        public float AverageEfficiency { get; set; } = 1.0f;

        // --- TOPLAM BONUSLAR ---
        public float TotalAttackPower { get; set; } = 0f;
        public float TotalArmor { get; set; } = 0f;
        public float TotalSpeed { get; set; } = 0f;
        public float TotalManeuverability { get; set; } = 0f;
        public float TotalCannonPower { get; set; } = 0f;
        public float TotalHitRate { get; set; } = 0f;
        public float TotalCriticalHitChance { get; set; } = 0f;
        public float TotalCriticalHitDamage { get; set; } = 0f;
        public float TotalSkillPower { get; set; } = 0f;
        public float TotalSkillCooldownReduction { get; set; } = 0f;
        public float TotalDodgeChance { get; set; } = 0f;

        // --- ŞİFA BONUSLARI ---
        public float TotalHealingPower { get; set; } = 0f;
        public float TotalHealingCannonPower { get; set; } = 0f;
        public float TotalHealingHitRate { get; set; } = 0f;
        public float TotalHealingCriticalChance { get; set; } = 0f;
        public float TotalHealingCriticalMultiplier { get; set; } = 0f;
        public float TotalHealingRange { get; set; } = 0f;

        // --- DİĞER BONUSLAR ---
        public int TotalMaxHull { get; set; } = 0;
        public int TotalMaxVigor { get; set; } = 0;
        public int TotalTradeCapacity { get; set; } = 0;
        public float TotalExplorationRange { get; set; } = 0f;

        /// <summary>
        /// Bonus açıklamasını formatlanmış şekilde döner
        /// </summary>
        public string GetBonusDescription()
        {
            var descriptions = new List<string>();

            if (TotalAttackPower > 0) descriptions.Add($"Saldırı Gücü: +{TotalAttackPower:F1}");
            if (TotalArmor > 0) descriptions.Add($"Zırh: +{TotalArmor:F1}");
            if (TotalSpeed > 0) descriptions.Add($"Hız: +{TotalSpeed:F1}");
            if (TotalManeuverability > 0) descriptions.Add($"Manevra: +{TotalManeuverability:F1}");
            if (TotalCannonPower > 0) descriptions.Add($"Top Gücü: +{TotalCannonPower:F1}");
            if (TotalHitRate > 0) descriptions.Add($"İsabet Oranı: +{TotalHitRate:F1}%");
            if (TotalCriticalHitChance > 0) descriptions.Add($"Kritik Şansı: +{TotalCriticalHitChance:F1}%");
            if (TotalHealingPower > 0) descriptions.Add($"Şifa Gücü: +{TotalHealingPower:F1}");
            if (TotalMaxHull > 0) descriptions.Add($"Maksimum Can: +{TotalMaxHull}");
            if (TotalTradeCapacity > 0) descriptions.Add($"Ticaret Kapasitesi: +{TotalTradeCapacity}");

            return descriptions.Count > 0 ? string.Join("\n", descriptions) : "Aktif bonus yok";
        }

        /// <summary>
        /// Crew durumunu özetler
        /// </summary>
        public string GetCrewSummary()
        {
            return $"Toplam Crew: {TotalActiveCrew} | Ortalama Tier: {AverageTier:F1} | " +
                   $"Etkinlik: %{AverageEfficiency * 100:F0} | Aylık Maaş: {TotalMonthlySalary} Gold";
        }
    }
}