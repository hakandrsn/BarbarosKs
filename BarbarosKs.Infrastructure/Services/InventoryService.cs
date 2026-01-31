using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Infrastructure.Services
{
    public class InventoryService(GameDbContext context, ILogger<InventoryService> logger) : IInventoryService
    {
        public async Task<int> AddItemToShipAsync(Guid shipId, int itemCode, int quantity)
        {
            // 1. Gemi ve Envanterini Çek
            var ship = await context.Ships
                .Include(s => s.Inventory)
                .FirstOrDefaultAsync(s => s.Id == shipId);

            if (ship == null)
            {
                logger.LogWarning("❌ Gemi bulunamadı: {ShipId}", shipId);
                return 0;
            }

            // 2. Eklenecek Eşyanın Bilgisini Çek (Stack Sınırı için)
            var itemDef = await context.Items.AsNoTracking()
                .FirstOrDefaultAsync(i => i.Code == itemCode);

            if (itemDef == null)
            {
                logger.LogWarning("❌ Item tanımı bulunamadı: {ItemCode}", itemCode);
                return 0;
            }

            int remainingToAdd = quantity;
            int totalAdded = 0;

            // 3. ADIM: Mevcut Yığınları Doldur (Stacking)
            // Sadece "Hold" (Ambar) veya "AmmoSlot" (Cephane) kısmındaki aynı itemları bul
            var existingStacks = ship.Inventory
                .Where(i => i.ItemCode == itemCode && !i.IsFull && 
                           (i.Location == ItemLocation.Hold || i.Location == ItemLocation.AmmoSlot))
                .OrderBy(i => i.Quantity) // Önce az olanları doldur
                .ToList();

            foreach (var stack in existingStacks)
            {
                if (remainingToAdd <= 0) break;

                int added = stack.AddQuantity(remainingToAdd);
                remainingToAdd -= added;
                totalAdded += added;
            }

            // 4. ADIM: Hala eklenecek varsa Yeni Slot Aç
            while (remainingToAdd > 0)
            {
                // Envanter kapasite kontrolü (Örn: 15 slot)
                if (ship.Inventory.Count >= ship.InventoryLength)
                {
                    logger.LogWarning("⚠️ Gemi envanteri dolu! Eklenemeyen miktar: {Remaining}", remainingToAdd);
                    break;
                }

                // Yeni bir stack oluştur
                // Eğer gülle ise otomatik AmmoSlot'a, değilse Hold'a atabiliriz. 
                // Şimdilik varsayılan Hold yapıyoruz, oyuncu sürükleyip takacak.
                var targetLocation = itemDef.Type == ItemType.Cannonball ? ItemLocation.AmmoSlot : ItemLocation.Hold;

                int amountForNewStack = Math.Min(remainingToAdd, itemDef.MaxStackSize);
                
                var newItem = new InventoryItem(shipId, itemCode, amountForNewStack)
                {
                    Location = targetLocation,
                    SlotIndex = FindFirstEmptySlotIndex(ship.Inventory), // Boş slot bulma metodu
                    IsEquipped = false
                };

                context.InventoryItems.Add(newItem);
                // Ship.Inventory koleksiyonuna da ekle ki döngüde count artsın
                ship.Inventory.Add(newItem); 

                remainingToAdd -= amountForNewStack;
                totalAdded += amountForNewStack;
            }

            // 5. Kaydet
            if (totalAdded > 0)
            {
                await context.SaveChangesAsync();
                logger.LogInformation("✅ Gemiye eşya eklendi. Gemi: {ShipId}, Item: {Code}, Adet: {Qty}", ship.Name, itemCode, totalAdded);
            }

            return totalAdded;
        }

        // Yardımcı Metod: İlk boş slot numarasını bulur (0, 1, 2... 15)
        private int FindFirstEmptySlotIndex(ICollection<InventoryItem> inventory)
        {
            var usedSlots = inventory.Select(i => i.SlotIndex).ToHashSet();
            for (int i = 0; i < 100; i++) // 100 güvenli sınır
            {
                if (!usedSlots.Contains(i)) return i;
            }
            return inventory.Count; // Fallback
        }
    }
}