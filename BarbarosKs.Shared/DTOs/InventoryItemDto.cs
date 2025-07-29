using System;

namespace BarbarosKs.Shared.DTOs
{
    public class InventoryItemDto
    {
        public Guid Id { get; set; }
        public Guid ShipId { get; set; }
        public int ItemCode { get; set; }
        public int Quantity { get; set; }
        
        // İlgili eşya bilgisi
        public ItemDto? Item { get; set; }
    }
}