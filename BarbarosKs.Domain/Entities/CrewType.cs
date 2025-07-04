using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Crew tiplerini temsil eden entity (CannonballType benzeri)
    /// Farklı seviyelerdeki crew'ları kategorize eder
    /// Örnek: "Acemi Tamirci", "Usta Tamirci", "Efsanevi Tamirci"
    /// </summary>
    public class CrewType
    {
        // EF Core için private constructor
        private CrewType() { }

        /// <summary>
        /// Yeni bir crew tipi oluşturur
        /// </summary>
        public CrewType(int code, string name, string description, CrewRole role, int tier)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Crew name cannot be empty", nameof(name));
            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Crew description cannot be empty", nameof(description));
            if (tier < 1 || tier > 5)
                throw new ArgumentOutOfRangeException(nameof(tier), "Tier must be between 1 and 5");

            Code = code;
            Name = name;
            Description = description;
            Role = role;
            Tier = tier;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
            IsActive = true;

            // Varsayılan değerleri ayarla
            SetDefaultStats();
        }

        #region Properties

        [Key] public int Id { get; private set; }
        [Required] public int Code { get; private set; } // Unique code
        [Required, MaxLength(100)] public string Name { get; private set; } = string.Empty;
        [Required, MaxLength(500)] public string Description { get; private set; } = string.Empty;
        
        [Required] public CrewRole Role { get; private set; } // Hangi role (Gunner, Engineer, vs.)
        [Required] public int Tier { get; private set; } // 1-5 arası seviye (1=Acemi, 5=Efsanevi)
        [Required] public ItemRarity Rarity { get; private set; } = ItemRarity.Common;

        // --- MALIYET VE GEREKSINIMLER ---
        public int HireCost { get; private set; } = 100; // İşe alma maliyeti
        public int MonthlySalary { get; private set; } = 50; // Aylık maaş
        public int RequiredLevel { get; private set; } = 1; // Gereken gemi seviyesi
        
        // --- STACKING VE LIMITS ---
        public int MaxSlots { get; private set; } = 1; // Aynı anda kaç tane çalışabilir (genelde 1)
        public int InventoryStackSize { get; private set; } = 10; // Gemide kaç tane bulunabilir

        // --- BONUS ÖZELLİKLER ---
        /// <summary>
        /// Crew'un sağladığı bonusları JSON formatında saklar
        /// CrewProperties sınıfını kullanır
        /// </summary>
        [MaxLength(2000)] public string? PropertiesJson { get; private set; }

        // --- META DATA ---
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }
        public bool IsActive { get; private set; } = true;

        #endregion

        #region Business Logic Methods

        /// <summary>
        /// Crew'un bonuslarını alır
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
        /// Crew'un bonuslarını ayarlar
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
        /// Crew istatistiklerini günceller
        /// </summary>
        public void UpdateStats(int hireCost, int monthlySalary, int requiredLevel, ItemRarity rarity)
        {
            HireCost = Math.Max(0, hireCost);
            MonthlySalary = Math.Max(0, monthlySalary);
            RequiredLevel = Math.Max(1, requiredLevel);
            Rarity = rarity;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Inventory ve slot ayarlarını günceller
        /// </summary>
        public void UpdateSlotSettings(int maxSlots, int inventoryStackSize)
        {
            MaxSlots = Math.Max(1, maxSlots);
            InventoryStackSize = Math.Max(1, inventoryStackSize);
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Crew açıklamasını döner
        /// </summary>
        public string GetFullDescription()
        {
            var properties = GetProperties();
            var description = $"{Name}\n{Description}\n\n";
            description += $"Rol: {GetRoleDisplayName()}\n";
            description += $"Seviye: {Tier}/5\n";
            description += $"Nadirlik: {GetRarityDisplayName()}\n";
            description += $"İşe Alma: {HireCost} Gold\n";
            description += $"Aylık Maaş: {MonthlySalary} Gold\n";
            description += $"Gereken Seviye: {RequiredLevel}\n\n";
            
            if (properties != null)
            {
                description += "Bonuslar:\n" + properties.GetDescription();
            }

            return description;
        }

        /// <summary>
        /// Role'ün görünen adını döner
        /// </summary>
        public string GetRoleDisplayName()
        {
            switch (Role)
            {
                case CrewRole.Captain:
                    return "Kaptan";
                case CrewRole.FirstMate:
                    return "Birinci Subay";
                case CrewRole.Navigator:
                    return "Seyir Subayı";
                case CrewRole.Gunner:
                    return "Topçu";
                case CrewRole.Engineer:
                    return "Mühendis";
                case CrewRole.Doctor:
                    return "Doktor";
                case CrewRole.Cook:
                    return "Aşçı";
                case CrewRole.Lookout:
                    return "Gözetlemeçi";
                case CrewRole.Quartermaster:
                    return "Levazımcı";
                case CrewRole.Sailor:
                    return "Denizci";
                case CrewRole.Carpenter:
                    return "Marangoz";
                case CrewRole.Surgeon:
                    return "Cerrah";
                default:
                    return "Bilinmeyen";
            }
        }

        /// <summary>
        /// Nadirlik seviyesinin görünen adını döner
        /// </summary>
        public string GetRarityDisplayName()
        {
            switch (Rarity)
            {
                case ItemRarity.Common:
                    return "Yaygın";
                case ItemRarity.Uncommon:
                    return "Az Bulunan";
                case ItemRarity.Rare:
                    return "Nadir";
                case ItemRarity.Epic:
                    return "Epik";
                case ItemRarity.Legendary:
                    return "Efsanevi";
                case ItemRarity.Mythical:
                    return "Mitolojik";
                default:
                    return "Bilinmeyen";
            }
        }

        #endregion

        #region Private Helper Methods

        /// <summary>
        /// Tier ve role'e göre varsayılan istatistikleri ayarlar
        /// </summary>
        private void SetDefaultStats()
        {
            // Tier'e göre maliyet ve maaş hesapla
            float tierMultiplier;
            switch (Tier)
            {
                case 1:
                    tierMultiplier = 1.0f;
                    break;
                case 2:
                    tierMultiplier = 2.0f;
                    break;
                case 3:
                    tierMultiplier = 4.0f;
                    break;
                case 4:
                    tierMultiplier = 8.0f;
                    break;
                case 5:
                    tierMultiplier = 15.0f;
                    break;
                default:
                    tierMultiplier = 1.0f;
                    break;
            }

            // Role'e göre base değerler
            int baseCost, baseSalary, baseLevel;
            ItemRarity baseRarity;
            
            switch (Role)
            {
                case CrewRole.Captain:
                    baseCost = 500;
                    baseSalary = 200;
                    baseLevel = 10;
                    baseRarity = ItemRarity.Epic;
                    break;
                case CrewRole.FirstMate:
                    baseCost = 300;
                    baseSalary = 150;
                    baseLevel = 5;
                    baseRarity = ItemRarity.Rare;
                    break;
                case CrewRole.Navigator:
                    baseCost = 250;
                    baseSalary = 120;
                    baseLevel = 3;
                    baseRarity = ItemRarity.Rare;
                    break;
                case CrewRole.Gunner:
                    baseCost = 200;
                    baseSalary = 100;
                    baseLevel = 1;
                    baseRarity = ItemRarity.Common;
                    break;
                case CrewRole.Engineer:
                    baseCost = 220;
                    baseSalary = 110;
                    baseLevel = 2;
                    baseRarity = ItemRarity.Uncommon;
                    break;
                case CrewRole.Doctor:
                    baseCost = 280;
                    baseSalary = 130;
                    baseLevel = 4;
                    baseRarity = ItemRarity.Rare;
                    break;
                case CrewRole.Cook:
                    baseCost = 150;
                    baseSalary = 80;
                    baseLevel = 1;
                    baseRarity = ItemRarity.Common;
                    break;
                case CrewRole.Lookout:
                    baseCost = 120;
                    baseSalary = 70;
                    baseLevel = 1;
                    baseRarity = ItemRarity.Common;
                    break;
                case CrewRole.Quartermaster:
                    baseCost = 180;
                    baseSalary = 90;
                    baseLevel = 2;
                    baseRarity = ItemRarity.Uncommon;
                    break;
                case CrewRole.Sailor:
                    baseCost = 100;
                    baseSalary = 50;
                    baseLevel = 1;
                    baseRarity = ItemRarity.Common;
                    break;
                case CrewRole.Carpenter:
                    baseCost = 200;
                    baseSalary = 100;
                    baseLevel = 2;
                    baseRarity = ItemRarity.Uncommon;
                    break;
                case CrewRole.Surgeon:
                    baseCost = 320;
                    baseSalary = 140;
                    baseLevel = 6;
                    baseRarity = ItemRarity.Epic;
                    break;
                default:
                    baseCost = 100;
                    baseSalary = 50;
                    baseLevel = 1;
                    baseRarity = ItemRarity.Common;
                    break;
            }

            HireCost = (int)(baseCost * tierMultiplier);
            MonthlySalary = (int)(baseSalary * tierMultiplier);
            RequiredLevel = Math.Max(1, baseLevel + (Tier - 1) * 2);
            
            // Tier'e göre nadirlik ayarla
            switch (Tier)
            {
                case 1:
                    Rarity = ItemRarity.Common;
                    break;
                case 2:
                    Rarity = ItemRarity.Uncommon;
                    break;
                case 3:
                    Rarity = ItemRarity.Rare;
                    break;
                case 4:
                    Rarity = ItemRarity.Epic;
                    break;
                case 5:
                    Rarity = ItemRarity.Legendary;
                    break;
                default:
                    Rarity = baseRarity;
                    break;
            }

            // Varsayılan bonusları ayarla
            var properties = CrewProperties.CreateDefaultForRole(Role, Tier);
            SetProperties(properties);
        }

        #endregion

        #region Factory Methods

        /// <summary>
        /// Acemi seviye crew oluşturur (Tier 1)
        /// </summary>
        public static CrewType CreateNovice(int code, CrewRole role, string name, string description)
        {
            return new CrewType(code, name, description, role, 1);
        }

        /// <summary>
        /// Deneyimli seviye crew oluşturur (Tier 2)
        /// </summary>
        public static CrewType CreateExperienced(int code, CrewRole role, string name, string description)
        {
            return new CrewType(code, name, description, role, 2);
        }

        /// <summary>
        /// Uzman seviye crew oluşturur (Tier 3)
        /// </summary>
        public static CrewType CreateExpert(int code, CrewRole role, string name, string description)
        {
            return new CrewType(code, name, description, role, 3);
        }

        /// <summary>
        /// Usta seviye crew oluşturur (Tier 4)
        /// </summary>
        public static CrewType CreateMaster(int code, CrewRole role, string name, string description)
        {
            return new CrewType(code, name, description, role, 4);
        }

        /// <summary>
        /// Efsanevi seviye crew oluşturur (Tier 5)
        /// </summary>
        public static CrewType CreateLegendary(int code, CrewRole role, string name, string description)
        {
            return new CrewType(code, name, description, role, 5);
        }

        #endregion
    }
} 