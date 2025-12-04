using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Item sistemi yönetimi için service implementation'ı
    /// Temiz, kaliteli ve maintainable yapı ile yazılmıştır
    /// </summary>
    public class ItemService : IItemService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ItemService> _logger;

        public ItemService(IServiceScopeFactory scopeFactory, ILogger<ItemService> logger)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Item'ı code'a göre getirir
        /// </summary>
        public async Task<Item?> GetItemByCodeAsync(int itemCode)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var item = await context.Items
                    .FirstOrDefaultAsync(i => i.Code == itemCode);

                if (item == null)
                {
                    _logger.LogWarning("Item bulunamadı: {ItemCode}", itemCode);
                    return null;
                }

                return item;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting item by code: {ItemCode}", itemCode);
                return null;
            }
        }

        /// <summary>
        /// Ship'in equipment bonuslarını hesaplar
        /// </summary>
        public async Task<StatsBonusDto> GetShipEquipmentBonusesAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                _logger.LogDebug("Ship equipment bonusları hesaplanıyor. ShipId: {ShipId}", shipId);

                // Ship'in equipment slot'larını getir
                var equipmentSlots = await context.ShipItems
                    .Include(e => e.Item)
                    .Where(e => e.ShipId == shipId && e.Location == ItemLocation.Equipped && e.Item != null)
                    .ToListAsync();

                if (!equipmentSlots.Any())
                {
                    _logger.LogDebug("Ship'te equipment bulunamadı. ShipId: {ShipId}", shipId);
                    return new StatsBonusDto();
                }

                var bonuses = new StatsBonusDto();

                foreach (var slot in equipmentSlots)
                {
                    if (slot.Item != null)
                    {
                        // Item'ın PropertiesJson'ından combat stat'larını çıkar
                        var itemStats = GetCombatStatsFromProperties(slot.Item.PropertiesJson);

                        // Bonusları ekle
                        bonuses.AttackPower += itemStats.AttackPower;
                        bonuses.Armor += itemStats.Armor;
                        bonuses.Speed += itemStats.Speed;
                        bonuses.Maneuverability += itemStats.Maneuverability;
                        bonuses.HitRate += itemStats.HitRate;
                        bonuses.CriticalHitChance += itemStats.CriticalHitChance;
                        bonuses.CriticalHitMultiplier += itemStats.CriticalHitMultiplier;
                        bonuses.Cooldown += itemStats.Cooldown;

                        _logger.LogDebug(
                            "Equipment bonus eklendi. Item: {ItemName}, AttackPower: {AttackPower}, Armor: {Armor}",
                            slot.Item.Name, itemStats.AttackPower, itemStats.Armor);
                    }
                }

                _logger.LogInformation(
                    "Ship equipment bonusları hesaplandı. ShipId: {ShipId}, TotalAttackPower: {AttackPower}, TotalArmor: {Armor}",
                    shipId, bonuses.AttackPower, bonuses.Armor);

                return bonuses;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating equipment bonuses for ship: {ShipId}", shipId);
                return new StatsBonusDto();
            }
        }

        /// <summary>
        /// PropertiesJson'dan combat stat'larını çıkarır
        /// </summary>
        private static StatsBonusDto GetCombatStatsFromProperties(string? propertiesJson)
        {
            if (string.IsNullOrEmpty(propertiesJson))
                return new StatsBonusDto();

            try
            {
                var properties =
                    System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(propertiesJson);
                if (properties == null)
                    return new StatsBonusDto();

                return new StatsBonusDto
                {
                    AttackPower = GetFloatValue(properties, "attackPower"),
                    Armor = GetFloatValue(properties, "armor"),
                    Speed = GetFloatValue(properties, "speed"),
                    Maneuverability = GetFloatValue(properties, "maneuverability"),
                    HitRate = GetFloatValue(properties, "hitRate"),
                    CriticalHitChance = GetFloatValue(properties, "criticalHitChance"),
                    CriticalHitMultiplier = GetFloatValue(properties, "CriticalHitMultiplier"),
                    Cooldown = GetFloatValue(properties, "cooldown"),

                    Range = GetFloatValue(properties, "range"),

                    SkillPower = GetFloatValue(properties, "skillPower"),
                    SkillCooldownReduction = GetFloatValue(properties, "skillCooldownReduction"),
                    DodgeChance = GetFloatValue(properties, "dodgeChance"),

                    HealingPower = GetFloatValue(properties, "healingPower"),
                    HealingHitRate = GetFloatValue(properties, "healingHitRate"),
                    HealingCriticalChance = GetFloatValue(properties, "healingCriticalChance"),
                    HealingCriticalMultiplier = GetFloatValue(properties, "healingCriticalMultiplier"),
                    HealingRange = GetFloatValue(properties, "healingRange"),

                    MaxHull = GetFloatValue(properties, "maxHull"),
                    MaxVigor = GetFloatValue(properties, "maxVigor"),
                    TradeCapacity = GetFloatValue(properties, "tradeCapacity"),
                    ExplorationRange = GetFloatValue(properties, "explorationRange")
                };
            }
            catch (Exception ex)
            {
                // JSON parse hatası durumunda boş stats döndür
                return new StatsBonusDto();
            }
        }

        /// <summary>
        /// Dictionary'den float değer çıkarır
        /// </summary>
        private static float GetFloatValue(Dictionary<string, object> properties, string key)
        {
            if (properties.TryGetValue(key, out var value))
            {
                if (value is JsonElement element)
                {
                    return element.ValueKind == JsonValueKind.Number ? element.GetSingle() : 0f;
                }
                else if (value is float floatValue)
                {
                    return floatValue;
                }
                else if (value is int intValue)
                {
                    return intValue;
                }
                else if (float.TryParse(value.ToString(), out var parsedValue))
                {
                    return parsedValue;
                }
            }

            return 0f;
        }

        /// <summary>
        /// Ship'in inventory item'larını getirir
        /// </summary>
        public async Task<IEnumerable<InventoryItemDto>> GetShipInventoryItemsAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventoryItems = await context.ShipItems
                    .Include(ii => ii.Item)
                    .Where(ii => ii.ShipId == shipId && ii.Location == ItemLocation.Hold)
                    .ToListAsync();

                return inventoryItems.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ship inventory items: {ShipId}", shipId);
                return Enumerable.Empty<InventoryItemDto>();
            }
        }

        /// <summary>
        /// Ship'e item ekler
        /// </summary>
        public async Task<bool> AddItemToShipAsync(Guid shipId, int itemCode, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships.FindAsync(shipId);
                var item = await context.Items.FirstOrDefaultAsync(i => i.Code == itemCode);

                if (ship == null || item == null)
                {
                    _logger.LogWarning("Ship veya Item bulunamadı. ShipId: {ShipId}, ItemCode: {ItemCode}", shipId,
                        itemCode);
                    return false;
                }

                var existingItem = await context.ShipItems
                    .FirstOrDefaultAsync(ii => ii.ShipId == shipId && ii.ItemCode == itemCode && ii.Location == ItemLocation.Hold);

                if (existingItem != null)
                {
                    existingItem.AddQuantity(quantity);
                }
                else
                {
                    var newInventoryItem = new ShipItem 
                    { 
                        ShipId = shipId, 
                        ItemCode = itemCode, 
                        Quantity = quantity,
                        Location = ItemLocation.Hold
                    };
                    await context.ShipItems.AddAsync(newInventoryItem);
                }

                await context.SaveChangesAsync();

                _logger.LogInformation(
                    "Item ship'e eklendi. ShipId: {ShipId}, ItemCode: {ItemCode}, Quantity: {Quantity}",
                    shipId, itemCode, quantity);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding item to ship: {ShipId}, ItemCode: {ItemCode}", shipId, itemCode);
                return false;
            }
        }

        /// <summary>
        /// Ship'ten item çıkarır
        /// </summary>
        public async Task<bool> RemoveItemFromShipAsync(Guid shipId, int itemCode, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventoryItem = await context.ShipItems
                    .FirstOrDefaultAsync(ii => ii.ShipId == shipId && ii.ItemCode == itemCode && ii.Location == ItemLocation.Hold);

                if (inventoryItem == null || inventoryItem.Quantity < quantity)
                {
                    _logger.LogWarning(
                        "Item çıkarılamadı. ShipId: {ShipId}, ItemCode: {ItemCode}, Quantity: {Quantity}",
                        shipId, itemCode, quantity);
                    return false;
                }

                inventoryItem.RemoveQuantity(quantity);

                if (inventoryItem.Quantity <= 0)
                {
                    context.ShipItems.Remove(inventoryItem);
                }

                await context.SaveChangesAsync();

                _logger.LogInformation(
                    "Item ship'ten çıkarıldı. ShipId: {ShipId}, ItemCode: {ItemCode}, Quantity: {Quantity}",
                    shipId, itemCode, quantity);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing item from ship: {ShipId}, ItemCode: {ItemCode}", shipId, itemCode);
                return false;
            }
        }

        #region Private Helper Methods

        private static InventoryItemDto MapToDto(ShipItem inventoryItem)
        {
            var itemStats = GetCombatStatsFromProperties(inventoryItem.Item?.PropertiesJson);

            return new InventoryItemDto
            {
                ItemCode = inventoryItem.ItemCode,
                Quantity = inventoryItem.Quantity,
                Item = inventoryItem.Item == null
                    ? null
                    : new ItemDto
                    {
                        Code = inventoryItem.Item.Code,
                        Name = inventoryItem.Item.Name,
                        Description = inventoryItem.Item.Description,
                        Type = inventoryItem.Item.Type,
                        Rarity = inventoryItem.Item.Rarity,
                    }
            };
        }

        #endregion
    }
}