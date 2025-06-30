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
    [JsonPropertyName("armor")] public float Armor { get; set; } = 0f;
    [JsonPropertyName("speed")] public float Speed { get; set; } = 0f;
    [JsonPropertyName("maneuverability")] public float Maneuverability { get; set; } = 0f;
    [JsonPropertyName("cannonPower")] public float CannonPower { get; set; } = 0f;
    [JsonPropertyName("hitRate")] public float HitRate { get; set; } = 0f;
    [JsonPropertyName("criticalHitChance")] public float CriticalHitChance { get; set; } = 0f;
    [JsonPropertyName("criticalHitDamage")] public float CriticalHitDamage { get; set; } = 0f;
    [JsonPropertyName("skillPower")] public float SkillPower { get; set; } = 0f;
    [JsonPropertyName("skillCooldownReduction")] public float SkillCooldownReduction { get; set; } = 0f;
    [JsonPropertyName("dodgeChance")] public float DodgeChance { get; set; } = 0f;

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
        return AttackPower + Armor + Speed + Maneuverability + CannonPower + 
               HitRate + CriticalHitChance + CriticalHitDamage + SkillPower + 
               SkillCooldownReduction + DodgeChance + HealingPower + 
               HealingCannonPower + HealingHitRate + HealingCriticalChance + 
               HealingCriticalMultiplier + HealingRange + MaxHull + MaxVigor + 
               TradeCapacity + ExplorationRange;
    }

    public override string GetDescription()
    {
        var descriptions = new List<string>();

        if (AttackPower > 0) descriptions.Add($"Saldırı Gücü: +{AttackPower}");
        if (Armor > 0) descriptions.Add($"Zırh: +{Armor}");
        if (Speed > 0) descriptions.Add($"Hız: +{Speed}");
        if (Maneuverability > 0) descriptions.Add($"Manevra: +{Maneuverability}");
        if (CannonPower > 0) descriptions.Add($"Top Gücü: +{CannonPower}");
        if (HitRate > 0) descriptions.Add($"İsabet Oranı: +{HitRate}%");
        if (CriticalHitChance > 0) descriptions.Add($"Kritik Şansı: +{CriticalHitChance}%");
        if (CriticalHitDamage > 0) descriptions.Add($"Kritik Hasarı: +{CriticalHitDamage}");
        if (SkillPower > 0) descriptions.Add($"Yetenek Gücü: +{SkillPower}");
        if (SkillCooldownReduction > 0) descriptions.Add($"Yetenek Hızı: +{SkillCooldownReduction}%");
        if (DodgeChance > 0) descriptions.Add($"Kaçınma: +{DodgeChance}%");
        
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
