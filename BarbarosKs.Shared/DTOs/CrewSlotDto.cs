using System;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class CrewSlotDto
    {
        public int SlotIndex { get; set; }
        public CrewRole Role { get; set; }
        public Guid? CrewId { get; set; }
        public string? CrewName { get; set; }
        public int CrewLevel { get; set; }
        public bool IsLocked { get; set; }
    }
}
