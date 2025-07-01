using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using BarbarosKs.Domain.Enums;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities;

/// <summary>
/// Gemi tayfasını temsil eden entity sınıfı.
/// Oyuncular bu tayfa üyelerini liste halinde görür ve gemide kullanır.
/// Her tayfa üyesi maksimum 5 seviye olabilir ve rolüne göre farklı bonuslar sağlar.
/// </summary>
public class ShipCrew
{
    #region Constructors

    // EF Core için private constructor
    private ShipCrew() { }

    /// <summary>
    /// Yeni bir tayfa üyesi oluşturur
    /// </summary>
    public ShipCrew(string name, CrewRole role, Guid shipId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Crew member name cannot be empty", nameof(name));
        if (shipId == Guid.Empty)
            throw new ArgumentException("Ship ID cannot be empty", nameof(shipId));

        Name = name;
        Role = role;
        ShipId = shipId;
        Level = 1;
        Experience = 0;
        Loyalty = 50;
        Salary = CalculateBaseSalary(role);
        HiredAt = DateTime.UtcNow;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        IsActive = true;

        // Rol ve seviyeye göre varsayılan bonusları ayarla
        InitializeProperties();
    }

    #endregion

    #region Properties

    [Key] public Guid Id { get; private set; } = Guid.NewGuid();

    [Required, MaxLength(100)] public string Name { get; private set; } = string.Empty;

    [Required] public CrewRole Role { get; private set; }

    // --- GEMİ İLİŞKİSİ ---
    [Required] public Guid ShipId { get; private set; }
    [ForeignKey(nameof(ShipId))] public Ship? Ship { get; private set; }

    // --- SEVIYE VE DENEYIM ---
    public int Level { get; private set; } = 1; // Maksimum 5
    public int Experience { get; private set; } = 0;
    public int ExperienceToNextLevel => CalculateExperienceForLevel(Level + 1) - Experience;
    public bool CanLevelUp => Level < 5 && Experience >= CalculateExperienceForLevel(Level + 1);

    // --- TAYFA ÖZELLİKLERİ ---
    public int Loyalty { get; private set; } = 50; // Sadakat (0-100)
    public int Salary { get; private set; } = 0; // Ödenen maaş
    public int Morale { get; private set; } = 75; // Moral (0-100)
    public int Fatigue { get; private set; } = 0; // Yorgunluk (0-100)

    // --- BONUS ÖZELLİKLER ---
    /// <summary>
    /// Tayfa üyesinin sağladığı bonusları JSON formatında saklar
    /// CrewProperties sınıfını kullanır
    /// </summary>
    [MaxLength(2000)] public string? PropertiesJson { get; private set; }

    // --- ZAMAN VERİLERİ ---
    public DateTime HiredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? LastWorkedAt { get; private set; } // Son çalışma tarihi

    // --- DURUM ---
    public bool IsActive { get; private set; } = true; // Aktif mi?
    public bool IsOnDuty { get; private set; } = true; // Görevde mi?
    public bool IsInjured { get; private set; } = false; // Yaralı mı?

    #endregion

    #region Business Logic Methods

    /// <summary>
    /// Tayfa üyesinin bonuslarını alır
    /// </summary>
    public CrewProperties? GetProperties()
    {
        if (string.IsNullOrEmpty(PropertiesJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<CrewProperties>(PropertiesJson);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Tayfa üyesinin bonuslarını ayarlar
    /// </summary>
    public void SetProperties(CrewProperties properties)
    {
        if (properties == null)
        {
            PropertiesJson = null;
            return;
        }

        try
        {
            PropertiesJson = JsonSerializer.Serialize(properties);
            UpdatedAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to serialize crew properties", ex);
        }
    }

    /// <summary>
    /// Tayfa üyesinin çalışıp çalışamayacağını kontrol eder
    /// </summary>
    public bool CanWork()
    {
        if (!IsActive) return false;
        if (IsInjured) return false;
        if (Loyalty < 10) return false; // Çok düşük sadakat
        if (Fatigue > 90) return false; // Çok yorgun
        return true;
    }

    /// <summary>
    /// Tayfa üyesinin etkinliğini hesaplar (0.0 - 1.0)
    /// </summary>
    public float CalculateEfficiency()
    {
        if (!CanWork()) return 0f;

        var loyaltyFactor = Loyalty / 100f;
        var moraleFactor = Morale / 100f;
        var fatigueFactor = (100 - Fatigue) / 100f;
        var levelFactor = 0.8f + (Level * 0.05f); // Level 1: 0.85, Level 5: 1.0

        return (loyaltyFactor + moraleFactor + fatigueFactor + levelFactor) / 4f;
    }

    /// <summary>
    /// Tayfa üyesinin sağladığı bonusları etkinlik ile çarparak döner
    /// </summary>
    public CrewProperties? GetEffectiveBonuses()
    {
        var properties = GetProperties();
        if (properties == null) return null;

        var efficiency = CalculateEfficiency();
        if (efficiency <= 0) return null;

        // Tüm bonusları etkinlik ile çarp
        return new CrewProperties
        {
            AttackPower = properties.AttackPower * efficiency,
            Armor = properties.Armor * efficiency,
            Speed = properties.Speed * efficiency,
            Maneuverability = properties.Maneuverability * efficiency,
            CannonPower = properties.CannonPower * efficiency,
            HitRate = properties.HitRate * efficiency,
            CriticalHitChance = properties.CriticalHitChance * efficiency,
            CriticalHitDamage = properties.CriticalHitDamage * efficiency,
            SkillPower = properties.SkillPower * efficiency,
            SkillCooldownReduction = properties.SkillCooldownReduction * efficiency,
            DodgeChance = properties.DodgeChance * efficiency,
            HealingPower = properties.HealingPower * efficiency,
            HealingCannonPower = properties.HealingCannonPower * efficiency,
            HealingHitRate = properties.HealingHitRate * efficiency,
            HealingCriticalChance = properties.HealingCriticalChance * efficiency,
            HealingCriticalMultiplier = properties.HealingCriticalMultiplier * efficiency,
            HealingRange = properties.HealingRange * efficiency,
            MaxHull = (int)(properties.MaxHull * efficiency),
            MaxVigor = (int)(properties.MaxVigor * efficiency),
            TradeCapacity = (int)(properties.TradeCapacity * efficiency),
            ExplorationRange = properties.ExplorationRange * efficiency,
            SpecialAbility = properties.SpecialAbility,
            AbilityValue = properties.AbilityValue * efficiency
        };
    }

    /// <summary>
    /// Tayfa üyesinin açıklamasını döner
    /// </summary>
    public string GetDescription()
    {
        var properties = GetProperties();
        var efficiency = CalculateEfficiency();
        
        var description = $"{Name} - {GetRoleDisplayName()}\n";
        description += $"Seviye: {Level}/5\n";
        description += $"Deneyim: {Experience}/{CalculateExperienceForLevel(Level + 1)}\n";
        description += $"Sadakat: {Loyalty}% | Moral: {Morale}% | Yorgunluk: {Fatigue}%\n";
        description += $"Etkinlik: %{efficiency * 100:F1}\n";
        
        if (properties != null)
        {
            description += "\nBonuslar:\n" + properties.GetDescription();
        }

        return description;
    }

    #endregion

    #region Level and Experience Methods

    /// <summary>
    /// Deneyim ekler ve gerekirse seviye atlatır
    /// </summary>
    public bool AddExperience(int amount)
    {
        if (amount <= 0 || Level >= 5) return false;

        Experience += amount;
        var leveledUp = false;

        while (CanLevelUp)
        {
            LevelUp();
            leveledUp = true;
        }

        UpdatedAt = DateTime.UtcNow;
        return leveledUp;
    }

    /// <summary>
    /// Seviye atlatır
    /// </summary>
    private void LevelUp()
    {
        if (Level >= 5) return;

        Level++;
        
        // Yeni seviyeye göre bonusları güncelle
        var newProperties = CrewProperties.CreateDefaultForRole(Role, Level);
        SetProperties(newProperties);
        
        // Maaşı artır
        Salary = CalculateBaseSalary(Role) + (Level * 10);
        
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Belirli bir seviye için gereken deneyimi hesaplar
    /// </summary>
    private int CalculateExperienceForLevel(int level)
    {
        return level switch
        {
            1 => 0,
            2 => 100,
            3 => 250,
            4 => 500,
            5 => 1000,
            _ => int.MaxValue
        };
    }

    #endregion

    #region Status Management Methods

    /// <summary>
    /// Sadakati değiştirir
    /// </summary>
    public void ChangeLoyalty(int amount)
    {
        Loyalty = Math.Clamp(Loyalty + amount, 0, 100);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Morali değiştirir
    /// </summary>
    public void ChangeMorale(int amount)
    {
        Morale = Math.Clamp(Morale + amount, 0, 100);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Yorgunluğu değiştirir
    /// </summary>
    public void ChangeFatigue(int amount)
    {
        Fatigue = Math.Clamp(Fatigue + amount, 0, 100);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Maaşı günceller
    /// </summary>
    public void UpdateSalary(int newSalary)
    {
        Salary = Math.Max(0, newSalary);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Yaralanma durumunu ayarlar
    /// </summary>
    public void SetInjured(bool injured)
    {
        IsInjured = injured;
        if (injured)
        {
            ChangeMorale(-20);
            ChangeFatigue(30);
        }
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Görev durumunu ayarlar
    /// </summary>
    public void SetOnDuty(bool onDuty)
    {
        IsOnDuty = onDuty;
        if (onDuty)
        {
            LastWorkedAt = DateTime.UtcNow;
        }
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Aktiflik durumunu ayarlar
    /// </summary>
    public void SetActive(bool active)
    {
        IsActive = active;
        if (!active)
        {
            IsOnDuty = false;
        }
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Dinlenme - yorgunluk ve moral iyileştirir
    /// </summary>
    public void Rest()
    {
        ChangeFatigue(-30);
        ChangeMorale(10);
        UpdatedAt = DateTime.UtcNow;
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Rolün görünen adını döner
    /// </summary>
    public string GetRoleDisplayName()
    {
        return Role switch
        {
            CrewRole.Captain => "Kaptan",
            CrewRole.FirstMate => "Birinci Subay",
            CrewRole.Navigator => "Seyir Subayı",
            CrewRole.Gunner => "Topçu",
            CrewRole.Engineer => "Mühendis",
            CrewRole.Doctor => "Doktor",
            CrewRole.Cook => "Aşçı",
            CrewRole.Lookout => "Gözetlemeçi",
            CrewRole.Quartermaster => "Levazımcı",
            CrewRole.Sailor => "Denizci",
            _ => "Bilinmeyen"
        };
    }

    /// <summary>
    /// Rol için temel maaşı hesaplar
    /// </summary>
    private int CalculateBaseSalary(CrewRole role)
    {
        return role switch
        {
            CrewRole.Captain => 200,
            CrewRole.FirstMate => 150,
            CrewRole.Navigator => 120,
            CrewRole.Gunner => 100,
            CrewRole.Engineer => 110,
            CrewRole.Doctor => 130,
            CrewRole.Cook => 80,
            CrewRole.Lookout => 70,
            CrewRole.Quartermaster => 90,
            CrewRole.Sailor => 50,
            _ => 50
        };
    }

    /// <summary>
    /// Rol ve seviyeye göre varsayılan bonusları başlatır
    /// </summary>
    private void InitializeProperties()
    {
        var properties = CrewProperties.CreateDefaultForRole(Role, Level);
        SetProperties(properties);
    }

    #endregion

    #region Factory Methods

    /// <summary>
    /// Rastgele bir tayfa üyesi oluşturur
    /// </summary>
    public static ShipCrew CreateRandom(Guid shipId, CrewRole? specificRole = null)
    {
        var random = new Random();
        var names = new[] { "Ahmet", "Mehmet", "Ali", "Veli", "Hasan", "Hüseyin", "Mustafa", "İbrahim", "Osman", "Yusuf" };
        var roles = Enum.GetValues<CrewRole>();
        
        var name = names[random.Next(names.Length)];
        var role = specificRole ?? roles[random.Next(roles.Length)];
        
        var crew = new ShipCrew(name, role, shipId);
        
        // Rastgele özellikler
        crew.Loyalty = random.Next(30, 80);
        crew.Morale = random.Next(50, 90);
        crew.Fatigue = random.Next(0, 30);
        
        return crew;
    }

    /// <summary>
    /// Belirli özelliklerde tayfa üyesi oluşturur
    /// </summary>
    public static ShipCrew CreateWithStats(string name, CrewRole role, Guid shipId, 
        int loyalty = 50, int morale = 75, int level = 1)
    {
        var crew = new ShipCrew(name, role, shipId)
        {
            Loyalty = Math.Clamp(loyalty, 0, 100),
            Morale = Math.Clamp(morale, 0, 100)
        };
        
        // Seviyeyi ayarla
        if (level > 1 && level <= 5)
        {
            crew.Level = level;
            crew.Experience = crew.CalculateExperienceForLevel(level);
            var properties = CrewProperties.CreateDefaultForRole(role, level);
            crew.SetProperties(properties);
            crew.Salary = crew.CalculateBaseSalary(role) + (level * 10);
        }
        
        return crew;
    }

    #endregion
}