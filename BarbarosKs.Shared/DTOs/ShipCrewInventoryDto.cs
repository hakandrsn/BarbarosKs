using System;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Gemi crew inventory'sini client'a taşıyan DTO
    /// </summary>
    public class ShipCrewInventoryDto
    {
        public Guid Id { get; set; }
        public Guid ShipId { get; set; }
        public int CrewTypeId { get; set; }
        public int Quantity { get; set; }
        
        // --- CREW TYPE INFO ---
        public CrewTypeDto? CrewType { get; set; }
        
        // --- COMPUTED PROPERTIES ---
        public bool CanBeUsed { get; set; }
        public int AvailableQuantity { get; set; }
        public string DisplayInfo { get; set; } = string.Empty;
        public float FillRatio { get; set; }
        public int RemainingSpace { get; set; }
        
        // --- META DATA ---
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
} 