using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BarbarosKs.Infrastructure.Services;

public class InventoryService(GameDbContext context, ILogger<InventoryService> logger) : IInventoryService
{
    public async Task<List<InventoryItem>> GetItems(Guid shipId)
    {
        throw new NotImplementedException("Use GetShipInventory instead");
    }

    public Task<InventoryItem> GetItem(Guid shipId, int itemCode)
    {
        throw new NotImplementedException();
    }

    public async Task<AddItemResponseDto> AddItemDetailed(AddItemProcess addItem)
    {
        return await AddItem(addItem.ShipId, addItem.ItemCode, addItem.Quantity, addItem.Source, addItem.Reason);
    }
    
    public async Task<AddItemResponseDto> AddItem(Guid shipId, int itemCode, int quantity, string source = "", string? reason = null)
    {
        int maxRetries = 3;
        int retryCount = 0;

        while (true)
        {
            try
            {
                return await AddItemInternal(shipId, itemCode, quantity, source, reason);
            }
            catch (DbUpdateException ex)
            {
                retryCount++;
                if (retryCount >= maxRetries)
                {
                    logger.LogError(ex, "Failed to add item after {MaxRetries} retries due to concurrency.", maxRetries);
                    return new AddItemResponseDto { Success = false, Reason = "System busy, please try again." };
                }
                logger.LogWarning("Concurrency conflict adding item, retrying ({RetryCount}/{MaxRetries})...", retryCount, maxRetries);
                
                // Clear change tracker to avoid stale state issues in next retry
                context.ChangeTracker.Clear();
            }
        }
    }

    private async Task<AddItemResponseDto> AddItemInternal(Guid shipId, int itemCode, int quantity, string source, string? reason)
    {
        var response = new AddItemResponseDto { TotalRequested = quantity, Success = false };
        
        var ship = await context.Ships.FindAsync(shipId);
        if (ship == null) { response.Reason = "Ship not found"; return response; }

        var item = await context.Items.FindAsync(itemCode);
        if (item == null) { response.Reason = "Item not found"; return response; }

        // Determine target location
        var targetLocation = item.Type == ItemType.Cannonball ? ItemLocation.AmmoSlot : ItemLocation.Hold;

        int remainingQuantity = quantity;
        var createdItems = new List<InventoryItemDto>();
        var updatedItems = new List<InventoryItemDto>();

        // 1. Try to stack
        if (item.IsStackable)
        {
            var existingStacks = await context.ShipItems
                .Where(x => x.ShipId == shipId && x.ItemCode == itemCode && x.Location == targetLocation)
                .OrderBy(x => x.Quantity) 
                .ToListAsync();

            foreach (var stack in existingStacks)
            {
                if (remainingQuantity <= 0) break;

                var space = item.MaxStackSize - stack.Quantity;
                if (space > 0)
                {
                    var addAmount = Math.Min(remainingQuantity, space);
                    stack.Quantity += addAmount;
                    remainingQuantity -= addAmount;
                    
                    updatedItems.Add(new InventoryItemDto { ItemCode = itemCode, Quantity = stack.Quantity });
                }
            }
        }

        // 2. Create new stacks if needed
        if (remainingQuantity > 0)
        {
            while (remainingQuantity > 0)
            {
                var addAmount = Math.Min(remainingQuantity, item.MaxStackSize);
                
                // Find empty slot
                int slotIndex = 0;
                var usedSlots = await context.ShipItems
                    .Where(x => x.ShipId == shipId && x.Location == targetLocation)
                    .Select(x => x.SlotIndex)
                    .ToListAsync();
                
                while (usedSlots.Contains(slotIndex)) slotIndex++;

                var newItem = new ShipItem
                {
                    ShipId = shipId,
                    ItemCode = itemCode,
                    Quantity = addAmount,
                    Location = targetLocation,
                    SlotIndex = slotIndex,
                    DynamicData = "{}" 
                };

                await context.ShipItems.AddAsync(newItem);
                createdItems.Add(new InventoryItemDto { ItemCode = itemCode, Quantity = addAmount });
                
                usedSlots.Add(slotIndex); 
                
                remainingQuantity -= addAmount;
            }
        }

        await context.SaveChangesAsync();

        // Log
        if (quantity - remainingQuantity > 0)
        {
             var log = new ItemLog
            {
                ShipId = shipId,
                ItemCode = itemCode,
                Quantity = quantity - remainingQuantity,
                Source = string.IsNullOrEmpty(source) ? "Unknown" : source,
                Reason = reason,
                Timestamp = DateTime.UtcNow
            };
            await context.ItemLogs.AddAsync(log);
            await context.SaveChangesAsync();
        }

        response.Success = true;
        response.TotalAdded = quantity - remainingQuantity;
        response.CreatedStacks = createdItems;
        response.UpdatedStacks = updatedItems;
        
        return response;
    }

    public async Task EquipItem(Guid shipId, Guid shipItemId, EquipmentSlotType targetSlot)
    {
        var shipItem = await context.ShipItems.FindAsync(shipItemId);
        if (shipItem == null || shipItem.ShipId != shipId) return; 
        
        // Load Item navigation property
        await context.Entry(shipItem).Reference(x => x.Item).LoadAsync();

        if (shipItem.Item.EquipmentSlot != targetSlot) 
        {
            return; 
        }

        var existingItemInSlot = await context.ShipItems
            .FirstOrDefaultAsync(x => x.ShipId == shipId && x.Location == ItemLocation.Equipped && x.EquippedSlot == targetSlot);

        if (existingItemInSlot != null)
        {
            existingItemInSlot.Location = ItemLocation.Hold;
            existingItemInSlot.EquippedSlot = null;
            
             int slotIndex = 0;
            var usedSlots = await context.ShipItems
                .Where(x => x.ShipId == shipId && x.Location == ItemLocation.Hold)
                .Select(x => x.SlotIndex)
                .ToListAsync();
            while (usedSlots.Contains(slotIndex)) slotIndex++;
            
            existingItemInSlot.SlotIndex = slotIndex;
        }

        shipItem.Location = ItemLocation.Equipped;
        shipItem.EquippedSlot = targetSlot;
        shipItem.SlotIndex = -1; 

        await context.SaveChangesAsync();
    }

    public async Task MoveItem(Guid shipItemId, int targetSlotIndex)
    {
        var shipItem = await context.ShipItems.FindAsync(shipItemId);
        if (shipItem == null) return;

        if (shipItem.Location != ItemLocation.Hold) return;

        var targetItem = await context.ShipItems
            .FirstOrDefaultAsync(x => x.ShipId == shipItem.ShipId && x.Location == ItemLocation.Hold && x.SlotIndex == targetSlotIndex);

        if (targetItem != null)
        {
            targetItem.SlotIndex = shipItem.SlotIndex;
        }

        shipItem.SlotIndex = targetSlotIndex;
        await context.SaveChangesAsync();
    }

    public async Task<List<ShipItem>> GetShipInventory(Guid shipId)
    {
        return await context.ShipItems
            .Where(x => x.ShipId == shipId)
            .Include(x => x.Item)
            .ToListAsync();
    }

    public async Task UnEquipItem(Guid shipId, EquipmentSlotType slot)
    {
        var item = await context.ShipItems
            .FirstOrDefaultAsync(x => x.ShipId == shipId && x.Location == ItemLocation.Equipped && x.EquippedSlot == slot);

        if (item == null) return;

        item.Location = ItemLocation.Hold;
        item.EquippedSlot = null;

        int slotIndex = 0;
        var usedSlots = await context.ShipItems
            .Where(x => x.ShipId == shipId && x.Location == ItemLocation.Hold)
            .Select(x => x.SlotIndex)
            .ToListAsync();
        while (usedSlots.Contains(slotIndex)) slotIndex++;

        item.SlotIndex = slotIndex;
        await context.SaveChangesAsync();
    }

    public async Task RemoveItem(Guid shipItemId, int quantity)
    {
        var item = await context.ShipItems.FindAsync(shipItemId);
        if (item == null) return;

        if (item.Quantity <= quantity)
        {
            context.ShipItems.Remove(item);
        }
        else
        {
            item.Quantity -= quantity;
        }
        await context.SaveChangesAsync();
    }

    public async Task UseItem(Guid shipItemId)
    {
        // For now, assume simple consumption (reduce quantity by 1)
        await RemoveItem(shipItemId, 1);
    }

    public async Task<ShipItem?> GetItemBySlot(Guid shipId, ItemLocation location, int slotIndex)
    {
        return await context.ShipItems
            .FirstOrDefaultAsync(x => x.ShipId == shipId && x.Location == location && x.SlotIndex == slotIndex);
    }
}