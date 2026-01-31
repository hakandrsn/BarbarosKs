using System.ComponentModel.DataAnnotations;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Domain.Entities
{
    public class CrewType
    {
        public int Id { get; private set; }

        [Required] public int Code { get; private set; }
        [Required, MaxLength(100)] public string Name { get; private set; } = string.Empty;
        [Required, MaxLength(500)] public string Description { get; private set; } = string.Empty;
        
        public CrewRole Role { get; private set; }
        public int Tier { get; private set; } // 1-5
        public ItemRarity Rarity { get; private set; }

        // --- Economics ---
        public int HireCost { get; private set; }
        public int MonthlySalary { get; private set; }
        public int RequiredLevel { get; private set; }
        
        public int MaxSlots { get; private set; } // Gemi başına max sayı
        public int InventoryStackSize { get; private set; }

        // --- JSON Stats ---
        // Bu alan Shared.DTOs.CrewStatsDto yapısının JSON halini tutar.
        [MaxLength(2000)] public string PropertiesJson { get; private set; }

        public bool IsActive { get; private set; } = true;
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        private CrewType() { }

        public CrewType(int code, string name, string description, CrewRole role, int tier, 
                        ItemRarity rarity, int hireCost, int salary, int reqLevel, string jsonStats)
        {
            Code = code;
            Name = name;
            Description = description;
            Role = role;
            Tier = tier;
            Rarity = rarity;
            HireCost = hireCost;
            MonthlySalary = salary;
            RequiredLevel = reqLevel;
            PropertiesJson = jsonStats;
            
            // Varsayılan değerler
            MaxSlots = 10; 
            InventoryStackSize = 100;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateStats(string jsonStats)
        {
            PropertiesJson = jsonStats;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}