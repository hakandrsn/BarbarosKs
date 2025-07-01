using System.Text.Json.Serialization;

namespace BarbarosKs.Domain.ValueObjects;

/// <summary>
/// Item PropertiesJson için temel sınıf
/// </summary>
public abstract class ItemProperties
{
    /// <summary>
    /// Eşyanın sağladığı toplam bonus değerini hesaplar
    /// </summary>
    public abstract float CalculateTotalBonus();
    
    /// <summary>
    /// Eşyanın özelliklerini açıklama metni olarak döner
    /// </summary>
    public abstract string GetDescription();
}

/// <summary>
/// Ekipman eşyalarının özellikleri
/// </summary>
public class EquipmentProperties : ItemProperties
{
    // --- SAVAŞ BONUSLARI ---
    [JsonPropertyName("attackPower")] public float AttackPower { get; set; } = 0f;
    [JsonPropertyName("attackRateBonus")] public float AttackRateBonus { get; set; } = 0f; // Saldırı hızı bonusu (%)
    [JsonPropertyName("attackRateFlat")] public float AttackRateFlat { get; set; } = 0f; // Saldırı hızı flat (-1 saniye)
    [JsonPropertyName("armor")] public float Armor { get; set; } = 0f;
    [JsonPropertyName("armorFlat")] public float ArmorFlat { get; set; } = 0f; // Zırh flat bonus
    [JsonPropertyName("speed")] public float Speed { get; set; } = 0f;
    [JsonPropertyName("speedFlat")] public float SpeedFlat { get; set; } = 0f; // Hız flat bonus
    [JsonPropertyName("maneuverability")] public float Maneuverability { get; set; } = 0f;
    [JsonPropertyName("maneuverabilityFlat")] public float ManeuverabilityFlat { get; set; } = 0f; // Manevra flat bonus
    [JsonPropertyName("cannonPower")] public float CannonPower { get; set; } = 0f;
    [JsonPropertyName("cannonPowerFlat")] public float CannonPowerFlat { get; set; } = 0f; // Top gücü flat bonus
    [JsonPropertyName("hitRate")] public float HitRate { get; set; } = 0f;
    [JsonPropertyName("hitRateFlat")] public float HitRateFlat { get; set; } = 0f; // İsabet flat bonus
    [JsonPropertyName("criticalHitChance")] public float CriticalHitChance { get; set; } = 0f;
    [JsonPropertyName("criticalHitChanceFlat")] public float CriticalHitChanceFlat { get; set; } = 0f; // Kritik şans flat bonus
    [JsonPropertyName("criticalHitDamage")] public float CriticalHitDamage { get; set; } = 0f;
    [JsonPropertyName("criticalHitDamageFlat")] public float CriticalHitDamageFlat { get; set; } = 0f; // Kritik hasar flat bonus
    [JsonPropertyName("skillPower")] public float SkillPower { get; set; } = 0f;
    [JsonPropertyName("skillPowerFlat")] public float SkillPowerFlat { get; set; } = 0f; // Yetenek gücü flat bonus
    [JsonPropertyName("skillCooldownReduction")] public float SkillCooldownReduction { get; set; } = 0f;
    [JsonPropertyName("skillCooldownReductionFlat")] public float SkillCooldownReductionFlat { get; set; } = 0f; // Yetenek hızı flat bonus
    [JsonPropertyName("dodgeChance")] public float DodgeChance { get; set; } = 0f;
    [JsonPropertyName("dodgeChanceFlat")] public float DodgeChanceFlat { get; set; } = 0f; // Kaçınma flat bonus

    // --- ŞİFA BONUSLARI ---
    [JsonPropertyName("healingPower")] public float HealingPower { get; set; } = 0f;
    [JsonPropertyName("healingCannonPower")] public float HealingCannonPower { get; set; } = 0f;
    [JsonPropertyName("healingHitRate")] public float HealingHitRate { get; set; } = 0f;
    [JsonPropertyName("healingCriticalChance")] public float HealingCriticalChance { get; set; } = 0f;
    [JsonPropertyName("healingCriticalMultiplier")] public float HealingCriticalMultiplier { get; set; } = 0f;
    [JsonPropertyName("healingRange")] public float HealingRange { get; set; } = 0f;

    // --- DİĞER BONUSLAR ---
    [JsonPropertyName("maxHull")] public int MaxHull { get; set; } = 0;
    [JsonPropertyName("maxVigor")] public int MaxVigor { get; set; } = 0;
    [JsonPropertyName("tradeCapacity")] public int TradeCapacity { get; set; } = 0;
    [JsonPropertyName("explorationRange")] public float ExplorationRange { get; set; } = 0f;

    public override float CalculateTotalBonus()
    {
        return AttackPower + AttackRateBonus + AttackRateFlat + Armor + ArmorFlat + 
               Speed + SpeedFlat + Maneuverability + ManeuverabilityFlat + 
               CannonPower + CannonPowerFlat + HitRate + HitRateFlat + 
               CriticalHitChance + CriticalHitChanceFlat + CriticalHitDamage + CriticalHitDamageFlat + 
               SkillPower + SkillPowerFlat + SkillCooldownReduction + SkillCooldownReductionFlat + 
               DodgeChance + DodgeChanceFlat + HealingPower + 
               HealingCannonPower + HealingHitRate + HealingCriticalChance + 
               HealingCriticalMultiplier + HealingRange + MaxHull + MaxVigor + 
               TradeCapacity + ExplorationRange;
    }

    public override string GetDescription()
    {
        var descriptions = new List<string>();

        if (AttackPower > 0) descriptions.Add($"Saldırı Gücü: +{AttackPower}");
        
        // Attack Rate bonusları
        if (AttackRateBonus > 0) descriptions.Add($"Saldırı Hızı: +{AttackRateBonus}%");
        if (AttackRateFlat != 0) descriptions.Add($"Saldırı Hızı: {AttackRateFlat:+0.0;-0.0}s");
        
        // Armor bonusları  
        if (Armor > 0) descriptions.Add($"Zırh: +{Armor}%");
        if (ArmorFlat > 0) descriptions.Add($"Zırh: +{ArmorFlat}");
        
        // Speed bonusları
        if (Speed > 0) descriptions.Add($"Hız: +{Speed}%");
        if (SpeedFlat > 0) descriptions.Add($"Hız: +{SpeedFlat}");
        
        // Maneuverability bonusları
        if (Maneuverability > 0) descriptions.Add($"Manevra: +{Maneuverability}%");
        if (ManeuverabilityFlat > 0) descriptions.Add($"Manevra: +{ManeuverabilityFlat}");
        
        // Cannon Power bonusları
        if (CannonPower > 0) descriptions.Add($"Top Gücü: +{CannonPower}%");
        if (CannonPowerFlat > 0) descriptions.Add($"Top Gücü: +{CannonPowerFlat}");
        
        // Hit Rate bonusları
        if (HitRate > 0) descriptions.Add($"İsabet Oranı: +{HitRate}%");
        if (HitRateFlat > 0) descriptions.Add($"İsabet Oranı: +{HitRateFlat}%");
        
        // Critical Hit Chance bonusları
        if (CriticalHitChance > 0) descriptions.Add($"Kritik Şansı: +{CriticalHitChance}%");
        if (CriticalHitChanceFlat > 0) descriptions.Add($"Kritik Şansı: +{CriticalHitChanceFlat}%");
        
        // Critical Hit Damage bonusları
        if (CriticalHitDamage > 0) descriptions.Add($"Kritik Hasarı: +{CriticalHitDamage}%");
        if (CriticalHitDamageFlat > 0) descriptions.Add($"Kritik Hasarı: +{CriticalHitDamageFlat}");
        
        // Skill Power bonusları
        if (SkillPower > 0) descriptions.Add($"Yetenek Gücü: +{SkillPower}%");
        if (SkillPowerFlat > 0) descriptions.Add($"Yetenek Gücü: +{SkillPowerFlat}");
        
        // Skill Cooldown Reduction bonusları
        if (SkillCooldownReduction > 0) descriptions.Add($"Yetenek Hızı: +{SkillCooldownReduction}%");
        if (SkillCooldownReductionFlat != 0) descriptions.Add($"Yetenek Hızı: {SkillCooldownReductionFlat:+0.0;-0.0}s");
        
        // Dodge Chance bonusları
        if (DodgeChance > 0) descriptions.Add($"Kaçınma: +{DodgeChance}%");
        if (DodgeChanceFlat > 0) descriptions.Add($"Kaçınma: +{DodgeChanceFlat}%");
        
        if (HealingPower > 0) descriptions.Add($"Şifa Gücü: +{HealingPower}");
        if (HealingCannonPower > 0) descriptions.Add($"Şifa Top Gücü: +{HealingCannonPower}");
        if (HealingHitRate > 0) descriptions.Add($"Şifa İsabeti: +{HealingHitRate}%");
        if (HealingCriticalChance > 0) descriptions.Add($"Şifa Kritiği: +{HealingCriticalChance}%");
        if (HealingCriticalMultiplier > 0) descriptions.Add($"Şifa Kritik Çarpanı: +{HealingCriticalMultiplier}");
        if (HealingRange > 0) descriptions.Add($"Şifa Menzili: +{HealingRange}");
        
        if (MaxHull > 0) descriptions.Add($"Maksimum Can: +{MaxHull}");
        if (MaxVigor > 0) descriptions.Add($"Maksimum Mana: +{MaxVigor}");
        if (TradeCapacity > 0) descriptions.Add($"Ticaret Kapasitesi: +{TradeCapacity}");
        if (ExplorationRange > 0) descriptions.Add($"Keşif Menzili: +{ExplorationRange}");

        return descriptions.Count > 0 ? string.Join("\n", descriptions) : "Bonus yok";
    }
}

/// <summary>
/// Tüketilebilir eşyaların özellikleri
/// </summary>
public class ConsumableProperties : ItemProperties
{
    [JsonPropertyName("healAmount")] public int HealAmount { get; set; } = 0;
    [JsonPropertyName("vigorAmount")] public int VigorAmount { get; set; } = 0;
    [JsonPropertyName("buffDuration")] public int BuffDurationSeconds { get; set; } = 0;
    [JsonPropertyName("buffType")] public string? BuffType { get; set; }
    [JsonPropertyName("buffValue")] public float BuffValue { get; set; } = 0f;

    public override float CalculateTotalBonus()
    {
        return HealAmount + VigorAmount + BuffValue;
    }

    public override string GetDescription()
    {
        var descriptions = new List<string>();

        if (HealAmount > 0) descriptions.Add($"Can İyileştirme: +{HealAmount}");
        if (VigorAmount > 0) descriptions.Add($"Mana İyileştirme: +{VigorAmount}");
        if (!string.IsNullOrEmpty(BuffType) && BuffValue > 0)
        {
            var duration = BuffDurationSeconds > 0 ? $" ({BuffDurationSeconds}s)" : "";
            descriptions.Add($"{BuffType}: +{BuffValue}{duration}");
        }

        return descriptions.Count > 0 ? string.Join("\n", descriptions) : "Etki yok";
    }
}

/// <summary>
/// Hammadde eşyalarının özellikleri
/// </summary>
public class MaterialProperties : ItemProperties
{
    [JsonPropertyName("craftingValue")] public int CraftingValue { get; set; } = 1;
    [JsonPropertyName("materialType")] public string? MaterialType { get; set; }
    [JsonPropertyName("purity")] public float Purity { get; set; } = 1.0f; // Saflık (1.0 = %100)

    public override float CalculateTotalBonus()
    {
        return CraftingValue * Purity;
    }

    public override string GetDescription()
    {
        var descriptions = new List<string>();

        descriptions.Add($"İşçilik Değeri: {CraftingValue}");
        if (!string.IsNullOrEmpty(MaterialType)) descriptions.Add($"Tür: {MaterialType}");
        if (Purity != 1.0f) descriptions.Add($"Saflık: %{Purity * 100:F1}");

        return string.Join("\n", descriptions);
    }
}
