using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Crew tiplerini client'a taşıyan DTO
    /// </summary>
    public class CrewTypeDto
    {
        public int Id { get; set; }
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        
        public CrewRole Role { get; set; }
        public int Tier { get; set; }
        public ItemRarity Rarity { get; set; }
        
        // --- MALIYET VE GEREKSINIMLER ---
        public int HireCost { get; set; }
        public int MonthlySalary { get; set; }
        public int RequiredLevel { get; set; }
        
        // --- STACKING VE LIMITS ---
        public int MaxSlots { get; set; }
        public int InventoryStackSize { get; set; }
        
        // --- BONUS ÖZELLİKLER ---
        public string? PropertiesJson { get; set; }
        
        // --- COMPUTED PROPERTIES ---
        public string RoleDisplayName { get; set; } = string.Empty;
        public string RarityDisplayName { get; set; } = string.Empty;
        public string FullDescription { get; set; } = string.Empty;
        
        // --- META DATA ---
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsActive { get; set; }
    }
} 