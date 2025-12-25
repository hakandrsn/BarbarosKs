using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class CrewDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public CrewRole Role { get; set; }
        public int Level { get; set; }
        public int Experience { get; set; }
        public int Loyalty { get; set; }
        public int Morale { get; set; }
        public int Fatigue { get; set; }
        public int Salary { get; set; }
        public bool IsActive { get; set; }
        public bool IsOnDuty { get; set; }
        
        // Bonus Properties
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }
        public float DodgeChance { get; set; }
        public float HealingPower { get; set; }
        public int MaxHull { get; set; }
        public int MaxVigor { get; set; }
        public float Range { get; set; }
        public float Cooldown { get; set; }
    }
}