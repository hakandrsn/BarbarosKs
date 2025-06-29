// --- Dosya: ItemAndInventoryDtos.cs ---

namespace BarbarosKs.Shared.DTOs.DTOs
{
    /// <summary>
    /// Bir eşyanın ana tanımını temsil eder.
    /// </summary>
    public class ItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "Cannonball", "Consumable", "Equipment"
        public string? IconUrl { get; set; }
    }

    /// <summary>
    /// Geminin ambarındaki bir eşya yığınını temsil eder.
    /// </summary>
    public class InventoryItemDto
    {
        public int ItemId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? IconUrl { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>
    /// Gemiye takılı bir ekipmanı ve yuvasını temsil eder.
    /// </summary>
    public class EquipmentSlotDto
    {
        public string SlotType { get; set; } = string.Empty; // "Cannon", "Sail"
        public ItemDto? EquippedItem { get; set; }
    }
}