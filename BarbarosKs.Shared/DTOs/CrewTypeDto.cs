using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class CrewTypeDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public CrewRole Role { get; set; }
        public int Tier { get; set; }
        public ItemRarity Rarity { get; set; }
        public int HireCost { get; set; }
        public int MonthlySalary { get; set; }
        public int RequiredLevel { get; set; }
        public CrewStatsDto Stats { get; set; } = new CrewStatsDto();
    }

    public class CrewStatsDto
    {
        // Basic
        public float attackPower { get; set; }
        public float armor { get; set; }
        
        // Tactical
        public float speed { get; set; }
        public float maneuverability { get; set; }
        
        // Combat
        public float hitRate { get; set; }
        public float criticalHitChance { get; set; }
        public float criticalHitMultiplier { get; set; }
        
        // Support
        public float healingPower { get; set; }
        public int maxHull { get; set; }
        public int maxVigor { get; set; }
        public int tradeCapacity { get; set; }
    }
}
