using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipCrewDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public CrewRole Role { get; set; }
        public Guid ShipId { get; set; }
        
        // --- SEVIYE VE DENEYIM ---
        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public int ExperienceToNextLevel { get; set; }
        public bool CanLevelUp { get; set; }
        
        // --- TAYFA ÖZELLİKLERİ ---
        public int Loyalty { get; set; } = 50;
        public int Salary { get; set; } = 0;
        public int Morale { get; set; } = 75;
        public int Fatigue { get; set; } = 0;
        
        // --- BONUS ÖZELLİKLER ---
        public string? PropertiesJson { get; set; }
        
        // --- ZAMAN VERİLERİ ---
        public DateTime HiredAt { get; set; }
        public DateTime? LastWorkedAt { get; set; }
        
        // --- DURUM ---
        public bool IsActive { get; set; } = true;
        public bool IsOnDuty { get; set; } = true;
        public bool IsInjured { get; set; } = false;
        
        // --- COMPUTED PROPERTIES ---
        public bool CanWork { get; set; }
        public float Efficiency { get; set; }
        public string RoleDisplayName { get; set; } = string.Empty;
    }
} 