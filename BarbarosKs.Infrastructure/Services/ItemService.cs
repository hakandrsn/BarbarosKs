using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using System.Text.Json;
using BarbarosKs.Shared.V2DTOs;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Infrastructure.Services
{
    public class ItemService(
        GameDbContext context, 
        ILogger<ItemService> logger) : IItemService
    {
        public async Task<IEnumerable<ItemDto>> GetAllItemsAsync()
        {
            var items = await context.Items
                .Where(i => i.IsActive)
                .AsNoTracking()
                .ToListAsync();

            return items.Select(MapToDto);
        }

        public async Task<IEnumerable<ItemDto>> GetItemsByTypeAsync(ItemType type)
        {
            var items = await context.Items
                .Where(i => i.IsActive && i.Type == type)
                .OrderBy(i => i.Code)
                .AsNoTracking()
                .ToListAsync();

            return items.Select(MapToDto);
        }

        public async Task<ItemDto?> GetItemByCodeAsync(int code)
        {
            var item = await context.Items
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Code == code);

            return item == null ? null : MapToDto(item);
        }

        // --- MAPPER ---
        private ItemDto MapToDto(BarbarosKs.Domain.Entities.Item entity)
        {
            var dto = new ItemDto
            {
                Code = entity.Code,
                Name = entity.Name,
                Description = entity.Description,
                Type = entity.Type,
                Rarity = entity.Rarity,
                IconName = entity.IconName,
                BuyPrice = entity.BuyPrice,
                SellPrice = entity.SellPrice,
                MaxStackSize = entity.MaxStackSize,
                Weight = entity.Weight,
                Properties = null // Default
            };

            // JSON Parse İşlemi (Kritik Nokta)
            if (!string.IsNullOrEmpty(entity.PropertiesJson) && entity.PropertiesJson != "{}")
            {
                try
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    dto.Properties = JsonSerializer.Deserialize<ItemPropertiesDto>(entity.PropertiesJson, options);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "JSON Parse Hatası! ItemCode: {Code}", entity.Code);
                }
            }

            return dto;
        }
    }
}