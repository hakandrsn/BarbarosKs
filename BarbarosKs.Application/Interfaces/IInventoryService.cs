using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Application.Interfaces;

public interface IInventoryService
{
    /// <summary>
    /// Gets the unified inventory for a ship
    /// </summary>
    Task<List<ShipItem>> GetShipInventory(Guid shipId);

    /// <summary>
    /// Adds an item to the ship's inventory (Unified)
    /// </summary>
    Task<AddItemResponseDto> AddItem(Guid shipId, int itemCode, int quantity, string source = "", string? reason = null);

    /// <summary>
    /// Equips an item from Hold to a specific slot
    /// </summary>
    Task EquipItem(Guid shipId, Guid shipItemId, EquipmentSlotType targetSlot);

    /// <summary>
    /// Moves an item within the Hold (reordering)
    /// </summary>
    Task MoveItem(Guid shipItemId, int targetSlotIndex);

    /// <summary>
    /// Unequips an item from a specific slot to the Hold
    /// </summary>
    Task UnEquipItem(Guid shipId, EquipmentSlotType slot);

    /// <summary>
    /// Removes (drops/destroys) an item or quantity from inventory
    /// </summary>
    Task RemoveItem(Guid shipItemId, int quantity);

    /// <summary>
    /// Uses a consumable item
    /// </summary>
    Task UseItem(Guid shipItemId);

    /// <summary>
    /// Helper to find an item by its location and slot index
    /// </summary>
    Task<ShipItem?> GetItemBySlot(Guid shipId, ItemLocation location, int slotIndex);

    // Backward compatibility / Wrappers
    Task<AddItemResponseDto> AddItemDetailed(AddItemProcess addItem);
}