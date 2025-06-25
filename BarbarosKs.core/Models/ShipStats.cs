namespace BarbarosKs.core.Models;

public class ShipStats
{
    // Başlangıç değerleri
    public float BaseAttackPower { get; set; } = 5;
    public float BaseHullDurability { get; set; } = 200;
    public float BaseArmor { get; set; } = 7;
    public float BaseSpeed { get; set; } = 100;
    public float BaseManeuverability { get; set; } = 50;
    public float BaseCannonPower { get; set; } = 1;
    public float BaseAccuracy { get; set; } = 70;
    public float BaseCriticalChance { get; set; } = 5;
    public float BaseCriticalDamage { get; set; } = 1.1f;
    public float BaseAbilityPower { get; set; } = 1;
    public float BaseCooldownReduction { get; set; } = 0;
    public float BaseTradingCapacity { get; set; } = 200;
    public float BaseExplorationRange { get; set; } = 50;
    public float BaseDodgeChance { get; set; } = 1;

    // Seviye başına artış değerleri
    public float AttackPowerPerLevel { get; set; } = 0.02f;
    public float HullDurabilityPerLevel { get; set; } = 32f;
    public float ArmorPerLevel { get; set; } = 0.08f;
    public float SpeedPerLevel { get; set; } = 0.5f;
    public float ManeuverabilityPerLevel { get; set; } = 0.5f;
    public float CannonPowerPerLevel { get; set; } = 0.005f;
    public float AccuracyPerLevel { get; set; } = 0.2f;
    public float CriticalChancePerLevel { get; set; } = 0.03f;
    public float CriticalDamagePerLevel { get; set; } = 0.005f;
    public float AbilityPowerPerLevel { get; set; } = 0.004f;
    public float CooldownReductionPerLevel { get; set; } = 0.2f;
    public float TradingCapacityPerLevel { get; set; } = 5f;
    public float ExplorationRangePerLevel { get; set; } = 0.25f;
    public float DodgeChancePerLevel { get; set; } = 0.01f;

    // Maksimum değerler
    public float MaxAttackPower { get; set; } = 25;
    public float MaxHullDurability { get; set; } = 3400;
    public float MaxArmor { get; set; } = 15;
    public float MaxSpeed { get; set; } = 150;
    public float MaxManeuverability { get; set; } = 100;
    public float MaxCannonPower { get; set; } = 1.5f;
    public float MaxAccuracy { get; set; } = 90;
    public float MaxCriticalChance { get; set; } = 8;
    public float MaxCriticalDamage { get; set; } = 1.6f;
    public float MaxAbilityPower { get; set; } = 1.4f;
    public float MaxCooldownReduction { get; set; } = 20;
    public float MaxTradingCapacity { get; set; } = 700;
    public float MaxExplorationRange { get; set; } = 75;
    public float MaxDodgeChance { get; set; } = 2;

    // Seviye ve isteğe bağlı diğer faktörlere göre stat değerini hesapla
    public float CalculateStat(string statName, int level)
    {
        // Yansıma (reflection) ile property ismine göre değeri bul
        var baseProperty = GetType().GetProperty($"Base{statName}");
        var perLevelProperty = GetType().GetProperty($"{statName}PerLevel");
        var maxProperty = GetType().GetProperty($"Max{statName}");

        if (baseProperty == null || perLevelProperty == null || maxProperty == null)
        {
            throw new ArgumentException($"Geçersiz stat adı: {statName}");
        }

        // Değerleri al
        var baseValue = (float)baseProperty.GetValue(this)!;
        var perLevelValue = (float)perLevelProperty.GetValue(this)!;
        var maxValue = (float)maxProperty.GetValue(this)!;

        // Seviye bazlı hesaplama
        var leveledValue = baseValue + (level * perLevelValue);

        // Maksimum değeri aşmamasını sağla
        return Math.Min(leveledValue, maxValue);
    }
}
