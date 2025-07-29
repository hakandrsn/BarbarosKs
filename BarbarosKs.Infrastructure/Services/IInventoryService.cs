using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.player;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.Infrastructure.Services;

public class InventoryService(GameDbContext context, ILogger<InventoryService> logger) : IInventoryService

{
    public Task<List<InventoryItem>> GetItems(Guid shipId)
    {
        var inventory = context.InventoryItems
            .Where(x => x.ShipId == shipId)
            .Include(y => y.Item).ToListAsync();
        return inventory;
    }

    public Task<InventoryItem> GetItem(Guid shipId, int itemCode)
    {
        throw new NotImplementedException();
    }

    public async Task<AddItemResponseDto> AddItemDetailed(AddItemProcess addItem)
    {
        var shipId = addItem.ShipId;
        var itemCode = addItem.ItemCode;
        var quantity = addItem.Quantity;
        
        var response = new AddItemResponseDto
        {
            TotalRequested = quantity,
            Success = false
        };
        
        // Debug için logging
        logger.LogInformation("AddItemDetailed çağrıldı: ShipId={ShipId}, ItemCode={ItemCode}, Quantity={Quantity}", 
            shipId, itemCode, quantity);
        
        // Ship'inellik kontrolü
        var ship = await context.Ships.FindAsync(shipId);
        if (ship != null)
        {
            logger.LogInformation("Ship bulundu: InventoryLength={InventoryLength}", ship.InventoryLength);
            
            // Eğer InventoryLength 0 ise, varsayılan değere güncelle
            if (ship.InventoryLength == 0)
            {
                ship.InventoryLength = 15;
                await context.SaveChangesAsync();
                logger.LogInformation("Ship InventoryLength güncellendi: {InventoryLength}", ship.InventoryLength);
            }
        }
        else
        {
            logger.LogWarning("Ship bulunamadı: ShipId={ShipId}", shipId);
            response.Reason = "Gemi bulunamadı";
            return response;
        }

        // Item bilgisini al
        var item = await context.Items.FindAsync(itemCode);
        if (item == null)
        {
            logger.LogWarning("Item bulunamadı: ItemCode={ItemCode}", itemCode);
            response.Reason = "Item bulunamadı";
            return response;
        }

        // Mevcut inventory item'larını al (aynı item'dan)
        var existingInventoryItems = await context.InventoryItems
            .Where(ii => ii.ShipId == shipId && ii.ItemCode == itemCode)
            .Include(ii => ii.Item)
            .ToListAsync();

        logger.LogInformation("Mevcut inventory item sayısı: {Count}", existingInventoryItems.Count);

        var remainingQuantity = quantity;
        var createdItems = new List<InventoryItem>();
        var updatedItems = new List<InventoryItem>();

        // Önce mevcut stack'lere ekle
        foreach (var existingItem in existingInventoryItems)
        {
            if (remainingQuantity <= 0) break;

            var originalQuantity = existingItem.Quantity;
            var addedToStack = existingItem.AddQuantity(remainingQuantity);
            remainingQuantity -= addedToStack;

            if (addedToStack > 0)
            {
                updatedItems.Add(existingItem);
                response.UpdatedStacks.Add(new InventoryItemDto
                {
                    Id = existingItem.Id,
                    ShipId = existingItem.ShipId,
                    ItemCode = existingItem.ItemCode,
                    Quantity = existingItem.Quantity
                });
            }

            logger.LogInformation("Mevcut stack'e eklendi: {Added}, Kalan: {Remaining}", addedToStack, remainingQuantity);
        }

        // Kalan miktar için yeni stack'ler oluştur
        while (remainingQuantity > 0)
        {
            // Envanter kapasitesi kontrolü
            var currentInventoryCount = await context.InventoryItems.CountAsync(ii => ii.ShipId == shipId);
            if (currentInventoryCount >= ship.InventoryLength)
            {
                logger.LogWarning("Envanter dolu: {CurrentCount}/{MaxCapacity}", currentInventoryCount, ship.InventoryLength);
                response.Reason = "Envanter dolu";
                break;
            }

            // Yeni stack oluştur
            var stackQuantity = Math.Min(remainingQuantity, item.MaxStackSize);
            var newInventoryItem = new InventoryItem(shipId, itemCode, stackQuantity);
            
            await context.InventoryItems.AddAsync(newInventoryItem);
            createdItems.Add(newInventoryItem);
            
            response.CreatedStacks.Add(new InventoryItemDto
            {
                Id = newInventoryItem.Id,
                ShipId = newInventoryItem.ShipId,
                ItemCode = newInventoryItem.ItemCode,
                Quantity = newInventoryItem.Quantity
            });
            
            remainingQuantity -= stackQuantity;
            
            logger.LogInformation("Yeni stack oluşturuldu: {Quantity}, Kalan: {Remaining}", stackQuantity, remainingQuantity);
        }

        // Değişiklikleri kaydet
        await context.SaveChangesAsync();

        // Response'u güncelle
        response.Success = true;
        response.TotalAdded = quantity - remainingQuantity;
        response.RemainingNotAdded = remainingQuantity;
        response.StacksCreated = createdItems.Count;
        response.StacksUpdated = updatedItems.Count;
        
        if (remainingQuantity > 0)
        {
            response.Message = $"Item eklendi. Eklenen: {response.TotalAdded}, Eklenemeyen: {remainingQuantity}";
        }
        else
        {
            response.Message = $"Tüm item'lar başarıyla eklendi. Toplam: {response.TotalAdded}";
        }
        
        logger.LogInformation("Item ekleme tamamlandı. Toplam eklenen: {TotalAdded}, Kalan eklenemeyen: {Remaining}", 
            response.TotalAdded, remainingQuantity);

        return response;
    }

    public Task RemoveItem(InventoryProcess process)
    {
        throw new NotImplementedException();
    }

    public Task MoveItem(InventoryProcess process)
    {
        throw new NotImplementedException();
    }

    public Task UseItem(InventoryProcess process)
    {
        throw new NotImplementedException();
    }
}