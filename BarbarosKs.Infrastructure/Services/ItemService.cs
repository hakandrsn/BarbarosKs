using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Text.Json;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Item yönetimi service implementation'ı
    /// </summary>
    public class ItemService : IItemService
    {
        private readonly GameDbContext _context;

        public ItemService(GameDbContext context)
        {
            _context = context;
        }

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
                            request.EquipmentSlot ?? EquipmentSlotType.Cannonball,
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
                                var props = JsonSerializer.Deserialize<Dictionary<string, object>>(request.PropertiesJson);
                                if (props?.ContainsKey("damage") == true)
                                {
                                    damage = Convert.ToInt32(props["damage"]);
                                }
                            }
                            catch
                            {
                                // Varsayılan damage kullan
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
                var codeProperty = typeof(Item).GetProperty("Code");
                if (codeProperty != null)
                {
                    // Unique code oluştur: ItemType + Random number
                    var uniqueCode = $"{(int)request.Type}{DateTime.UtcNow.Ticks % 100000:D5}";
                    codeProperty.SetValue(item, int.Parse(uniqueCode.Substring(0, Math.Min(uniqueCode.Length, 9))));
                }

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
                _context.Items.Add(item);
                await _context.SaveChangesAsync();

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
            var item = await _context.Items
                .FirstOrDefaultAsync(x => x.Id == itemId && x.IsActive);

            return item != null ? MapToDto(item) : null;
        }

        /// <summary>
        /// Tüm itemları getirir (sayfalama ile)
        /// </summary>
        public async Task<IEnumerable<ItemDto>> GetAllItemsAsync(int page = 1, int pageSize = 50)
        {
            var items = await _context.Items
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
            var items = await _context.Items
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

            var items = await _context.Items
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
            var item = await _context.Items
                .FirstOrDefaultAsync(x => x.Id == itemId && x.IsActive);

            if (item == null)
                return null;

            // Update metodunu kullan (domain entity'de varsa)
            // Şimdilik basit update
            item.UpdateInfo(request.Name, request.Description);
            
            // Diğer alanları güncellemek için reflection veya özel update metodları gerekli
            // Domain entity'de bu metodlar olmalı

            await _context.SaveChangesAsync();
            return MapToDto(item);
        }

        /// <summary>
        /// Item'ı siler (soft delete)
        /// </summary>
        public async Task<bool> DeleteItemAsync(int itemId)
        {
            var item = await _context.Items
                .FirstOrDefaultAsync(x => x.Id == itemId);

            if (item == null)
                return false;

            item.SetActive(false);
            await _context.SaveChangesAsync();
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