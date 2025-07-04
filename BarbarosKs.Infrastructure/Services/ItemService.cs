using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Item yönetimi service implementation'ı
    /// </summary>
    public class ItemService(GameDbContext context, ILogger<AuthService> logger) : IItemService
    {
        /// <summary>
        /// Yeni bir item oluşturur
        /// </summary>
        public async Task<ItemDto?> CreateItemAsync(CreateItemRequestDto request)
        {
            try
            {
                Item item;

                // Item tipine göre uygun factory metodu kullan
                switch (request.Type)
                {
                    case ItemType.Equipment:
                        item = Item.CreateEquipment(
                            request.Name,
                            request.Description,
                            request.EquipmentSlot ?? EquipmentSlotType.ActiveCannonball,
                            request.RequiredLevel,
                            request.Rarity,
                            request.Durability);
                        break;

                    case ItemType.Cannonball:
                        // Cannonball için özel factory metod - damage PropertiesJson'dan alınır
                        int damage = 50; // Varsayılan hasar
                        if (!string.IsNullOrEmpty(request.PropertiesJson))
                        {
                            try
                            {
                                var props =
                                    JsonSerializer.Deserialize<Dictionary<string, object>>(request.PropertiesJson);
                                if (props?.ContainsKey("damage") == true)
                                {
                                    damage = Convert.ToInt32(props["damage"]);
                                }
                            }
                            catch
                            {
                                // Varsayılan damage kullan (50)
                            }
                        }

                        item = Item.CreateCannonball(
                            request.Name,
                            request.Description,
                            damage,
                            request.MaxStackSize,
                            request.Rarity,
                            request.Weight);
                        break;

                    case ItemType.Consumable:
                        item = Item.CreateConsumable(
                            request.Name,
                            request.Description,
                            request.MaxStackSize,
                            request.CooldownSeconds,
                            request.Rarity);
                        break;

                    case ItemType.Material:
                    case ItemType.Generic:
                        item = Item.CreateMaterial(
                            request.Name,
                            request.Description,
                            request.MaxStackSize,
                            request.Rarity);
                        break;

                    case ItemType.QuestItem:
                        item = Item.CreateQuestItem(request.Name, request.Description);
                        break;

                    default:
                        // Varsayılan constructor kullan
                        item = new Item(request.Name, request.Type, request.Description);
                        break;
                }

                // Ekstra özellikleri set et (reflection yerine sadece public olan field'lar)
                // Private field'lar için Item entity'sinde update metodları olmalı

                // Code field'ını set et (unique olması gerekiyor)
                item.UpdateCode(GenerateItemCode(request.Type, request.Rarity));

                // Icon ve Sprite field'larını set et (tüm tipler için)
                if (!string.IsNullOrEmpty(request.Icon))
                {
                    var iconProperty = typeof(Item).GetProperty("Icon");
                    iconProperty?.SetValue(item, request.Icon);
                }

                if (!string.IsNullOrEmpty(request.Sprite))
                {
                    var spriteProperty = typeof(Item).GetProperty("Sprite");
                    spriteProperty?.SetValue(item, request.Sprite);
                }

                // Cannonball dışındaki tipler için ekstra field'ları set et
                if (request.Type != ItemType.Cannonball)
                {
                    // Diğer eksik field'ları reflection ile set et
                    typeof(Item).GetProperty("RequiredLevel")?.SetValue(item, request.RequiredLevel);
                    typeof(Item).GetProperty("Weight")?.SetValue(item, request.Weight);

                    // PropertiesJson'u set et (Cannonball kendi PropertiesJson'ını oluşturuyor)
                    if (!string.IsNullOrEmpty(request.PropertiesJson))
                    {
                        var propertiesJsonProperty = typeof(Item).GetProperty("PropertiesJson");
                        if (propertiesJsonProperty != null)
                        {
                            propertiesJsonProperty.SetValue(item, request.PropertiesJson);
                        }
                    }
                }

                // Fiyat bilgilerini güncelle (Cannonball kendi fiyatını hesaplıyor, ama override edilebilir)
                if (request.Type != ItemType.Cannonball || request.VendorSellPrice > 0)
                {
                    item.UpdatePrices(request.VendorSellPrice, request.VendorBuyPrice);
                }

                // Expiration date set et
                if (request.ExpirationDate.HasValue)
                {
                    item.SetExpiration(request.ExpirationDate.Value);
                }

                // Veritabanına ekle
                context.Items.Add(item);
                await context.SaveChangesAsync();

                // DTO'ya çevir ve dön
                return MapToDto(item);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Item oluşturulurken hata oluştu: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// ID'ye göre item getirir
        /// </summary>
        public async Task<ItemDto?> GetItemByIdAsync(int itemId)
        {
            var item = await context.Items
                .FirstOrDefaultAsync(x => x.Id == itemId && x.IsActive);

            return item != null ? MapToDto(item) : null;
        }

        /// <summary>
        /// Tüm itemları getirir (sayfalama ile)
        /// </summary>
        public async Task<IEnumerable<ItemDto>> GetAllItemsAsync(int page = 1, int pageSize = 50)
        {
            var items = await context.Items
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return items.Select(MapToDto);
        }

        /// <summary>
        /// Item tipine göre itemları getirir
        /// </summary>
        public async Task<IEnumerable<ItemDto>> GetItemsByTypeAsync(ItemType itemType)
        {
            var items = await context.Items
                .Where(x => x.Type == itemType && x.IsActive)
                .OrderBy(x => x.Name)
                .ToListAsync();

            return items.Select(MapToDto);
        }

        /// <summary>
        /// Item adına göre arama yapar
        /// </summary>
        public async Task<IEnumerable<ItemDto>> SearchItemsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllItemsAsync();

            var items = await context.Items
                .Where(x => x.IsActive &&
                            (x.Name.Contains(searchTerm) || x.Description.Contains(searchTerm)))
                .OrderBy(x => x.Name)
                .ToListAsync();

            return items.Select(MapToDto);
        }

        /// <summary>
        /// Item bilgilerini günceller
        /// </summary>
        public async Task<ItemDto?> UpdateItemAsync(int itemId, CreateItemRequestDto request)
        {
            var item = await context.Items
                .FirstOrDefaultAsync(x => x.Id == itemId && x.IsActive);

            if (item == null)
                return null;

            // Update metodunu kullan (domain entity'de varsa)
            // Şimdilik basit update
            item.UpdateInfo(request.Name, request.Description);

            // Diğer alanları güncellemek için reflection veya özel update metodları gerekli
            // Domain entity'de bu metodlar olmalı

            await context.SaveChangesAsync();
            return MapToDto(item);
        }

        /// <summary>
        /// Item'ı siler (soft delete)
        /// </summary>
        public async Task<bool> DeleteItemAsync(int itemId)
        {
            var item = await context.Items
                .FirstOrDefaultAsync(x => x.Id == itemId);

            if (item == null)
                return false;

            item.SetActive(false);
            await context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Cannonball tipindeki itemları getirir
        /// </summary>
        public async Task<IEnumerable<ItemDto>> GetCannonballsAsync()
        {
            return await GetItemsByTypeAsync(ItemType.Cannonball);
        }

        /// <summary>
        /// Belirli bir player'ın sahip olduğu itemları getirir
        /// </summary>
        public async Task<IEnumerable<InventoryItemDto>> GetPlayerItemsAsync(int playerId)
        {
            // Bu metod için Inventory entity'si ve ilişkileri gerekli
            // Şimdilik boş dönüyoruz, ileride implement edilecek
            return new List<InventoryItemDto>();
        }

        /// <summary>
        /// Ship'in sahip olduğu cannonball'ları getirir
        /// </summary>
        public async Task<IEnumerable<InventoryItemDto>> GetShipCannonballsAsync(Guid shipId)
        {
            var cannonballs = await context.InventoryItems
                .Include(i => i.Item)
                .Where(i => i.ShipId == shipId &&
                            i.Item.Type == ItemType.Cannonball &&
                            i.Quantity > 0 &&
                            i.Item.IsActive)
                .OrderByDescending(i => i.Item.VendorSellPrice) // Güçlü gülleler önce
                .Select(i => new InventoryItemDto
                {
                    Id = i.Id,
                    ShipId = i.ShipId,
                    ItemId = i.ItemId,
                    Quantity = i.Quantity,
                    Item = MapToDto(i.Item)
                })
                .ToListAsync();

            return cannonballs;
        }

        /// <summary>
        /// Ship'e cannonball ekler (satın alma veya loot)
        /// </summary>
        public async Task<bool> AddCannonballToShipAsync(Guid shipId, int cannonballItemId, int quantity)
        {
            try
            {
                // Cannonball item'ının geçerli olduğunu kontrol et
                var cannonballItem = await context.Items
                    .FirstOrDefaultAsync(i => i.Id == cannonballItemId &&
                                              i.Type == ItemType.Cannonball &&
                                              i.IsActive);

                if (cannonballItem == null)
                {
                    logger.LogWarning("❌ Geçersiz cannonball item: {ItemId}", cannonballItemId);
                    return false;
                }

                // Ship'in Hold'unda bu item zaten var mı?
                var existingInventoryItem = await context.InventoryItems
                    .FirstOrDefaultAsync(i => i.ShipId == shipId && i.ItemId == cannonballItemId);

                if (existingInventoryItem != null)
                {
                    // Varsa quantity artır
                    var maxStack = cannonballItem.MaxStackSize;
                    var canAdd = Math.Min(quantity, maxStack - existingInventoryItem.Quantity);

                    if (canAdd > 0)
                    {
                        existingInventoryItem.Quantity += canAdd;
                        await context.SaveChangesAsync();

                        logger.LogInformation(
                            "✅ Cannonball eklendi (mevcut stack): {CannonballName} x{Quantity} → Ship: {ShipId}",
                            cannonballItem.Name, canAdd, shipId);
                        return true;
                    }
                    else
                    {
                        logger.LogWarning("⚠️ Stack dolu, cannonball eklenemedi: {CannonballName}",
                            cannonballItem.Name);
                        return false;
                    }
                }
                else
                {
                    // Yoksa yeni inventory item oluştur
                    var inventoryItem = new InventoryItem(shipId, cannonballItemId, quantity);
                    // {
                    //     Id = Guid.NewGuid(),
                    //     ShipId = shipId,
                    //     ItemId = cannonballItemId,
                    //     Quantity = Math.Min(quantity, cannonballItem.MaxStackSize)
                    // };

                    context.InventoryItems.Add(inventoryItem);
                    await context.SaveChangesAsync();

                    logger.LogInformation(
                        "✅ Cannonball eklendi (yeni stack): {CannonballName} x{Quantity} → Ship: {ShipId}",
                        cannonballItem.Name, inventoryItem.Quantity, shipId);
                    return true;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Cannonball ekleme hatası: Ship={ShipId}, Item={ItemId}, Quantity={Quantity}",
                    shipId, cannonballItemId, quantity);
                return false;
            }
        }

        /// <summary>
        /// Ship'in aktif cannonball tipini değiştirir
        /// </summary>
        public async Task<bool> SetActiveCannonballAsync(Guid shipId, int cannonballTypeCode)
        {
            try
            {
                var ship = await context.Ships
                    .Include(s => s.Hold)
                    .ThenInclude(h => h.Item)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                // Seçili cannonball'ın ship'te olup olmadığını kontrol et
                var cannonball = ship.Hold.FirstOrDefault(item =>
                    item.Item?.Code == cannonballTypeCode &&
                    item.Item.Type == ItemType.Cannonball &&
                    item.Quantity > 0
                );

                if (cannonball == null)
                {
                    logger.LogWarning("❌ Cannonball bulunamadı veya stock yok: {CannonballCode}", cannonballTypeCode);
                    return false;
                }

                ship.SetActiveCannonball(cannonballTypeCode);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ Aktif cannonball değiştirildi: {CannonballName} → Ship: {ShipId}",
                    cannonball.Item.Name, shipId);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "❌ Aktif cannonball değiştirme hatası: Ship={ShipId}, CannonballCode={CannonballCode}",
                    shipId, cannonballTypeCode);
                return false;
            }
        }

        /// <summary>
        /// Item tipine ve rarity'ye göre uygun code oluşturur
        /// </summary>
        private int GenerateItemCode(ItemType itemType, ItemRarity rarity)
        {
            return itemType switch
            {
                ItemType.Cannonball => rarity switch
                {
                    ItemRarity.Common => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.CANNONBALL_STANDARD, GetNextCannonballCode(ItemCategoryCode.CANNONBALL_STANDARD)),
                    ItemRarity.Rare or ItemRarity.Uncommon => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.CANNONBALL_SPECIAL, GetNextCannonballCode(ItemCategoryCode.CANNONBALL_SPECIAL)),
                    ItemRarity.Epic or ItemRarity.Legendary or ItemRarity.Mythical => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.CANNONBALL_LEGENDARY, GetNextCannonballCode(ItemCategoryCode.CANNONBALL_LEGENDARY)),
                    _ => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.CANNONBALL_STANDARD, GetNextCannonballCode(ItemCategoryCode.CANNONBALL_STANDARD))
                },
                ItemType.Equipment => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.ARMOR, GetNextItemCode(ItemCategoryCode.ARMOR)),
                ItemType.Material => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.MATERIALS, GetNextItemCode(ItemCategoryCode.MATERIALS)),
                ItemType.Consumable => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.CONSUMABLES, GetNextItemCode(ItemCategoryCode.CONSUMABLES)),
                ItemType.QuestItem => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.QUEST_ITEMS, GetNextItemCode(ItemCategoryCode.QUEST_ITEMS)),
                _ => ItemCategoryCode.GenerateNextCode(ItemCategoryCode.MATERIALS, GetNextItemCode(ItemCategoryCode.MATERIALS))
            };
        }

        /// <summary>
        /// Belirli kategori için en yüksek mevcut kodu getirir
        /// </summary>
        private int GetNextCannonballCode(int categoryBase)
        {
            var maxCode = context.Items
                .Where(i => i.Code >= categoryBase && i.Code < categoryBase + 1000)
                .Select(i => i.Code)
                .DefaultIfEmpty(categoryBase)
                .Max();
            
            return maxCode;
        }

        /// <summary>
        /// Belirli kategori için en yüksek mevcut kodu getirir (genel items)
        /// </summary>
        private int GetNextItemCode(int categoryBase)
        {
            var maxCode = context.Items
                .Where(i => i.Code >= categoryBase && i.Code < categoryBase + 1000)
                .Select(i => i.Code)
                .DefaultIfEmpty(categoryBase)
                .Max();
            
            return maxCode;
        }

        /// <summary>
        /// Item entity'sini DTO'ya çevirir
        /// </summary>
        private static ItemDto MapToDto(Item item)
        {
            return new ItemDto
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                Type = item.Type,
                Icon = item.Icon,
                Sprite = item.Sprite,
                Code = item.Code,
                RequiredLevel = item.RequiredLevel,
                Weight = item.Weight,
                MaxStackSize = item.MaxStackSize,
                Rarity = item.Rarity,
                EquipmentSlot = item.EquipmentSlot,
                Durability = item.Durability,
                MaxDurability = item.MaxDurability,
                IsTradable = item.IsTradable,
                IsUnique = item.IsUnique,
                IsQuestItem = item.IsQuestItem,
                VendorSellPrice = item.VendorSellPrice,
                VendorBuyPrice = item.VendorBuyPrice,
                IsConsumable = item.IsConsumable,
                CooldownSeconds = item.CooldownSeconds,
                UsageLimit = item.UsageLimit,
                ExpirationDate = item.ExpirationDate,
                PropertiesJson = item.PropertiesJson,
                CreatedAt = item.CreatedAt,
                IsActive = item.IsActive
            };
        }
    }
}