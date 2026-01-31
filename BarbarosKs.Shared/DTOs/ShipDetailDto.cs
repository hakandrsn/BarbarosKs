using System;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipDetailDto
    {
        public Guid ShipId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public int Level { get; set; }
        public long Experience { get; set; }
        public long RequiredExperienceForNextLevel { get; set; }
        public ShipType ShipType { get; set; }

        public float CurrentHull { get; set; }
        public float MaxHull { get; set; }
        public float CurrentVigor { get; set; }
        public float MaxVigor { get; set; }

        public int Gold { get; set; }
        public int Silver { get; set; }

        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }
    }
}
