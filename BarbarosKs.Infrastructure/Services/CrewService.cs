using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Crew sistemi yönetimi için service implementation'ı
    /// Temiz, kaliteli ve maintainable yapı ile yazılmıştır
    /// </summary>
    public class CrewService : ICrewService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<CrewService> _logger;

        public CrewService(IServiceScopeFactory scopeFactory, ILogger<CrewService> logger)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        #region CrewType Management

        public async Task<IEnumerable<CrewTypeDto>> GetAllCrewTypesAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewTypes = await context.CrewTypes
                    .OrderBy(ct => ct.Role)
                    .ThenBy(ct => ct.Tier)
                    .ToListAsync();

                return crewTypes.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all crew types");
                throw;
            }
        }

        public async Task<IEnumerable<CrewTypeDto>> GetActiveCrewTypesAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewTypes = await context.CrewTypes
                    .Where(ct => ct.IsActive)
                    .OrderBy(ct => ct.Role)
                    .ThenBy(ct => ct.Tier)
                    .ToListAsync();

                return crewTypes.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving active crew types");
                throw;
            }
        }

        public async Task<IEnumerable<CrewTypeDto>> GetCrewTypesByRoleAsync(CrewRole role)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewTypes = await context.CrewTypes
                    .Where(ct => ct.Role == role && ct.IsActive)
                    .OrderBy(ct => ct.Tier)
                    .ToListAsync();

                return crewTypes.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew types for role {Role}", role);
                throw;
            }
        }

        public async Task<IEnumerable<CrewTypeDto>> GetCrewTypesByTierAsync(int tier)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewTypes = await context.CrewTypes
                    .Where(ct => ct.Tier == tier && ct.IsActive)
                    .OrderBy(ct => ct.Role)
                    .ToListAsync();

                return crewTypes.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew types for tier {Tier}", tier);
                throw;
            }
        }

        public async Task<CrewTypeDto?> GetCrewTypeByIdAsync(int id)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewType = await context.CrewTypes
                    .FirstOrDefaultAsync(ct => ct.Id == id);

                return crewType != null ? MapToDto(crewType) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew type by id {Id}", id);
                throw;
            }
        }

        public async Task<CrewTypeDto?> GetCrewTypeByCodeAsync(int code)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewType = await context.CrewTypes
                    .FirstOrDefaultAsync(ct => ct.Code == code);

                return crewType != null ? MapToDto(crewType) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew type by code {Code}", code);
                throw;
            }
        }

        #endregion

        #region Ship Crew Inventory Management

        public async Task<IEnumerable<ShipCrewInventoryDto>> GetShipCrewInventoryAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventory = await context.ShipCrewInventories
                    .Include(sci => sci.CrewType)
                    .Where(sci => sci.ShipId == shipId)
                    .OrderBy(sci => sci.CrewType!.Role)
                    .ThenBy(sci => sci.CrewType!.Tier)
                    .ToListAsync();

                return inventory.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew inventory for ship {ShipId}", shipId);
                throw;
            }
        }

        public async Task<IEnumerable<ShipCrewInventoryDto>> GetShipCrewByRoleAsync(Guid shipId, CrewRole role)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventory = await context.ShipCrewInventories
                    .Include(sci => sci.CrewType)
                    .Where(sci => sci.ShipId == shipId && sci.CrewType!.Role == role)
                    .OrderBy(sci => sci.CrewType!.Tier)
                    .ToListAsync();

                return inventory.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew inventory for ship {ShipId} and role {Role}", shipId, role);
                throw;
            }
        }

        public async Task<bool> AddCrewToShipAsync(Guid shipId, int crewTypeId, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships.FindAsync(shipId);
                var crewType = await context.CrewTypes.FindAsync(crewTypeId);

                if (ship == null || crewType == null || !crewType.IsActive)
                {
                    return false;
                }

                var existingInventory = await context.ShipCrewInventories
                    .FirstOrDefaultAsync(sci => sci.ShipId == shipId && sci.CrewTypeId == crewTypeId);

                if (existingInventory != null)
                {
                    existingInventory.AddCrew(quantity);
                }
                else
                {
                    var newInventory = new ShipCrewInventory(shipId, crewTypeId, quantity);
                    await context.ShipCrewInventories.AddAsync(newInventory);
                }

                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding crew to ship {ShipId}", shipId);
                return false;
            }
        }

        public async Task<bool> RemoveCrewFromShipAsync(Guid shipId, int crewTypeId, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventory = await context.ShipCrewInventories
                    .FirstOrDefaultAsync(sci => sci.ShipId == shipId && sci.CrewTypeId == crewTypeId);

                if (inventory == null || !inventory.RemoveCrew(quantity))
                {
                    return false;
                }

                if (inventory.Quantity <= 0)
                {
                    context.ShipCrewInventories.Remove(inventory);
                }

                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing crew from ship {ShipId}", shipId);
                return false;
            }
        }

        public async Task<bool> ClearShipCrewInventoryAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventories = await context.ShipCrewInventories
                    .Where(sci => sci.ShipId == shipId)
                    .ToListAsync();

                context.ShipCrewInventories.RemoveRange(inventories);
                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing crew inventory for ship {ShipId}", shipId);
                return false;
            }
        }

        #endregion


        #region Private Helper Methods

        private static CrewTypeDto MapToDto(CrewType crewType)
        {
            var dto = new CrewTypeDto
            {
                Code = crewType.Code,
                Name = crewType.Name,
                Description = crewType.Description,
                Role = crewType.Role,
                Tier = crewType.Tier,
                Rarity = crewType.Rarity,
                HireCost = crewType.HireCost,
                MonthlySalary = crewType.MonthlySalary,
                RequiredLevel = crewType.RequiredLevel,
                Stats = new CrewStatsDto() // Default
            };

            if (!string.IsNullOrEmpty(crewType.PropertiesJson))
            {
                try
                {
                     var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                     var stats = System.Text.Json.JsonSerializer.Deserialize<CrewStatsDto>(crewType.PropertiesJson, options);
                     if (stats != null) dto.Stats = stats;
                }
                catch
                {
                    // Ignore json error
                }
            }
            return dto;
        }

        private static ShipCrewInventoryDto MapToDto(ShipCrewInventory inventory)
        {
            return new ShipCrewInventoryDto
            {
                Id = inventory.Id,
                // ShipId removed from DTO ? No, let's check. DTO has Id, CrewTypeCode, Quantity.
                // We need to map Code from CrewType. If CrewType is null, we might have issue.
                // Assuming CrewType is included.
                CrewTypeCode = inventory.CrewType?.Code ?? 0, 
                Quantity = inventory.Quantity
            };
        }

        /*
        private static CrewDto MapCrewToDto(ShipCrew crew)
        {
            // Removed
             return null;
        }
        */

        private static int CalculateMaxCrewCapacity(int shipLevel, ShipType shipType)
        {
            var baseCapacity = shipType switch
            {
                ShipType.Gonzales => 15,
                ShipType.Marta => 25,
                _ => 20
            };

            return baseCapacity + (shipLevel * 2);
        }

        #endregion
    }
}