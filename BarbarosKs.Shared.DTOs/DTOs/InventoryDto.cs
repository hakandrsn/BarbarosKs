using System;

namespace BarbarosKs.core.DTOs
{
    public class EquipmentSummaryDto
    {
        public int ItemId { get; set; }
        public string Name { get; set; }
        public string SlotType { get; set; }
        public int Level { get; set; }
        public string Rarity { get; set; }
        public string? IconUrl { get; set; }
    }

    public class InventorySummaryDto
    {
        public int ItemId { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Quantity { get; set; }
        public int TotalValue { get; set; }
        public string? IconUrl { get; set; }
    }

    public class ItemDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public int Level { get; set; }
        public string Description { get; set; }
        public int Value { get; set; }
    }
}