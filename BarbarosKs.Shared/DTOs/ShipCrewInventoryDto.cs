using System;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipCrewInventoryDto
    {
        public Guid Id { get; set; }
        public int CrewTypeCode { get; set; }
        public int Quantity { get; set; }
        
        // Helper accessors for UI
        public CrewTypeDto? CrewType { get; set; }
    }
}
