using System;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2DTOs;

namespace BarbarosKs.Shared.DTOs
{
    public class EquipmentSlotDto
    {
        public Guid Id { get; set; }
        public Guid ShipId { get; set; }
        public int ItemCode { get; set; }
        public EquipmentSlotType SlotType { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // İlgili eşya bilgisi
        public ItemDto? Item { get; set; }
    }
}