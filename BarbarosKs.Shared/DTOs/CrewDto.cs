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
        public float TotalHitRate { get; set; } = 0f;
        public float TotalCriticalHitChance { get; set; } = 0f;
        public float TotalCriticalHitMultiplier { get; set; } = 0f;
        public float TotalSkillPower { get; set; } = 0f;
        public float TotalSkillCooldownReduction { get; set; } = 0f;
        public float TotalDodgeChance { get; set; } = 0f;

        public float TotalCooldown { get; set; } = 0f;

        // --- ŞİFA BONUSLARI ---
        public float TotalHealingPower { get; set; } = 0f;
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
            if (TotalHitRate > 0) descriptions.Add($"İsabet Oranı: +{TotalHitRate:F1}%");
            if (TotalCriticalHitChance > 0) descriptions.Add($"Kritik Şansı: +{TotalCriticalHitChance:F1}%");
            if (TotalHealingPower > 0) descriptions.Add($"Şifa Gücü: +{TotalHealingPower:F1}");
            if (TotalMaxHull > 0) descriptions.Add($"Maksimum Can: +{TotalMaxHull}");
            if (TotalTradeCapacity > 0) descriptions.Add($"Ticaret Kapasitesi: +{TotalTradeCapacity}");
            if (TotalCooldown > 0) descriptions.Add($"Top Yükleme Süresi: +{TotalCooldown:F1} saniye");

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
    public class CrewTypeDto
    {
        public int Id { get; set; }
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        
        public CrewRole Role { get; set; }
        public int Tier { get; set; }
        public ItemRarity Rarity { get; set; }
        
        // --- MALIYET VE GEREKSINIMLER ---
        public int HireCost { get; set; }
        public int MonthlySalary { get; set; }
        public int RequiredLevel { get; set; }
        
        // --- STACKING VE LIMITS ---
        public int MaxSlots { get; set; }
        public int InventoryStackSize { get; set; }
        
        // --- BONUS ÖZELLİKLER ---
        public string? PropertiesJson { get; set; }
        
        // --- COMPUTED PROPERTIES ---
        public string RoleDisplayName { get; set; } = string.Empty;
        public string RarityDisplayName { get; set; } = string.Empty;
        public string FullDescription { get; set; } = string.Empty;
        
        // --- META DATA ---
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsActive { get; set; }
    }
    
    public class HireCrewRequestDto
    {
        public Guid ShipId { get; set; }
        public int CrewTypeId { get; set; }
        public int Quantity { get; set; }
    }
    
    public class ShipCrewInventoryDto
    {
        public Guid Id { get; set; }
        public Guid ShipId { get; set; }
        public int CrewTypeId { get; set; }
        public int Quantity { get; set; }
        
        // --- CREW TYPE INFO ---
        public CrewTypeDto? CrewType { get; set; }
        
        // --- COMPUTED PROPERTIES ---
        public bool CanBeUsed { get; set; }
        public int AvailableQuantity { get; set; }
        public string DisplayInfo { get; set; } = string.Empty;
        public float FillRatio { get; set; }
        public int RemainingSpace { get; set; }
        
        // --- META DATA ---
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}