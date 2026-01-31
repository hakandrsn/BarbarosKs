using System;

namespace BarbarosKs.Shared.DTOs
{
    public class HireCrewRequestDto
    {
        public int CrewTypeCode { get; set; }
        public int Quantity { get; set; } = 1;
    }
}
