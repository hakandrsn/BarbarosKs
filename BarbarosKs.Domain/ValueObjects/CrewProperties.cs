using System.Text.Json.Serialization;
using BarbarosKs.Domain.Enums;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.ValueObjects;

/// <summary>
/// Tayfa üyelerinin PropertiesJson için özellik sınıfı
/// </summary>
public class CrewProperties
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

    // --- ÖZEL YETENEKLER ---
    [JsonPropertyName("specialAbility")] public string? SpecialAbility { get; set; }
    [JsonPropertyName("abilityValue")] public float AbilityValue { get; set; } = 0f;

    /// <summary>
    /// Tayfa üyesinin sağladığı toplam bonus değerini hesaplar
    /// </summary>
    public float CalculateTotalBonus()
    {
        return AttackPower + Armor + Speed + Maneuverability + CannonPower + 
               HitRate + CriticalHitChance + CriticalHitDamage + SkillPower + 
               SkillCooldownReduction + DodgeChance + HealingPower + 
               HealingCannonPower + HealingHitRate + HealingCriticalChance + 
               HealingCriticalMultiplier + HealingRange + MaxHull + MaxVigor + 
               TradeCapacity + ExplorationRange + AbilityValue;
    }

    /// <summary>
    /// Tayfa üyesinin özelliklerini açıklama metni olarak döner
    /// </summary>
    public string GetDescription()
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

        if (!string.IsNullOrEmpty(SpecialAbility) && AbilityValue > 0)
            descriptions.Add($"{SpecialAbility}: +{AbilityValue}");

        return descriptions.Count > 0 ? string.Join("\n", descriptions) : "Bonus yok";
    }

    /// <summary>
    /// CrewRole ve level'a göre varsayılan bonusları oluşturur
    /// </summary>
    public static CrewProperties CreateDefaultForRole(CrewRole role, int level)
    {
        var properties = new CrewProperties();
        var levelMultiplier = level * 0.2f; // Her level %20 bonus

        switch (role)
        {
            case CrewRole.Captain:
                properties.AttackPower = 2f + levelMultiplier;
                properties.SkillPower = 1f + levelMultiplier;
                properties.SpecialAbility = "Liderlik";
                properties.AbilityValue = 5f + (level * 2f);
                break;

            case CrewRole.FirstMate:
                properties.Maneuverability = 3f + levelMultiplier;
                properties.SkillCooldownReduction = 2f + levelMultiplier;
                properties.SpecialAbility = "Koordinasyon";
                properties.AbilityValue = 3f + (level * 1.5f);
                break;

            case CrewRole.Navigator:
                properties.Speed = 4f + levelMultiplier;
                properties.ExplorationRange = 5f + levelMultiplier;
                properties.SpecialAbility = "Navigasyon";
                properties.AbilityValue = 10f + (level * 3f);
                break;

            case CrewRole.Gunner:
                properties.CannonPower = 0.1f + (level * 0.02f);
                properties.HitRate = 5f + levelMultiplier;
                properties.CriticalHitChance = 1f + (level * 0.3f);
                properties.SpecialAbility = "Topçuluk";
                properties.AbilityValue = 8f + (level * 2f);
                break;

            case CrewRole.Engineer:
                properties.Armor = 2f + levelMultiplier;
                properties.MaxHull = 20 + (level * 10);
                properties.SpecialAbility = "Tamir";
                properties.AbilityValue = 15f + (level * 5f);
                break;

            case CrewRole.Doctor:
                properties.HealingPower = 3f + levelMultiplier;
                properties.HealingCannonPower = 0.1f + (level * 0.02f);
                properties.HealingHitRate = 5f + levelMultiplier;
                properties.SpecialAbility = "Tıp";
                properties.AbilityValue = 12f + (level * 4f);
                break;

            case CrewRole.Cook:
                properties.MaxVigor = 15 + (level * 8);
                properties.SkillCooldownReduction = 3f + levelMultiplier;
                properties.SpecialAbility = "Moral";
                properties.AbilityValue = 5f + (level * 2f);
                break;

            case CrewRole.Lookout:
                properties.DodgeChance = 1f + (level * 0.2f);
                properties.CriticalHitChance = 2f + levelMultiplier;
                properties.SpecialAbility = "Gözetleme";
                properties.AbilityValue = 8f + (level * 2.5f);
                break;

            case CrewRole.Quartermaster:
                properties.TradeCapacity = 50 + (level * 25);
                properties.SpecialAbility = "Lojistik";
                properties.AbilityValue = 20f + (level * 8f);
                break;

            case CrewRole.Sailor:
                properties.Speed = 2f + levelMultiplier;
                properties.Maneuverability = 2f + levelMultiplier;
                properties.SpecialAbility = "Denizcilik";
                properties.AbilityValue = 3f + (level * 1f);
                break;
        }

        return properties;
    }
}
