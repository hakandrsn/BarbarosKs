using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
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

        #region Active Crew Management (Slot System)

        public async Task<Dictionary<CrewRole, ShipCrewDto?>> GetActiveCrewSlotsAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var activeCrew = await context.Ships
                    .Where(s => s.Id == shipId)
                    .SelectMany(s => s.Crew)
                    .Where(c => c.IsActive)
                    .ToListAsync();

                var result = new Dictionary<CrewRole, ShipCrewDto?>();

                foreach (CrewRole role in Enum.GetValues(typeof(CrewRole)).Cast<CrewRole>())
                {
                    var crewMember = activeCrew.FirstOrDefault(c => c.Role == role);
                    result[role] = crewMember == null ? null : MapCrewToDto(crewMember);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving active crew slots for ship {ShipId}", shipId);
                throw;
            }
        }

        public async Task<bool> AssignCrewToSlotAsync(Guid shipId, CrewRole role, int crewTypeId)
        {
            // TODO: Future implementation for slot system
            _logger.LogInformation("Crew slot assignment placeholder");
            await Task.CompletedTask;
            return true;
        }

        public async Task<bool> UnassignCrewFromSlotAsync(Guid shipId, CrewRole role)
        {
            // TODO: Future implementation for slot system
            _logger.LogInformation("Crew slot unassignment placeholder");
            await Task.CompletedTask;
            return true;
        }

        public async Task<bool> ClearAllCrewSlotsAsync(Guid shipId)
        {
            // TODO: Future implementation for slot system
            _logger.LogInformation("Clear all crew slots placeholder");
            await Task.CompletedTask;
            return true;
        }

        public async Task<CrewDto> GetTotalCrewBonusesAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Crew)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    return new CrewDto();
                }

                var activeCrew = ship.GetActiveCrew().ToList();
                var crewDto = new CrewDto
                {
                    TotalActiveCrew = activeCrew.Count,
                    CrewCountByRole = new Dictionary<CrewRole, int>(),
                    TotalMonthlySalary = activeCrew.Sum(c => c.Salary),
                    AverageTier = activeCrew.Any() ? (float)activeCrew.Average(c => c.Level) : 1.0f,
                    AverageEfficiency = activeCrew.Any() ? (float)activeCrew.Average(c => c.CalculateEfficiency()) : 1.0f
                };

                // Role sayıları ve bonuslar
                foreach (CrewRole role in Enum.GetValues(typeof(CrewRole)).Cast<CrewRole>())
                {
                    crewDto.CrewCountByRole[role] = activeCrew.Count(c => c.Role == role);
                }

                // Bonusları topla
                foreach (var crew in activeCrew)
                {
                    var bonuses = crew.GetEffectiveBonuses();
                    if (bonuses != null)
                    {
                        crewDto.TotalAttackPower += bonuses.AttackPower;
                        crewDto.TotalArmor += bonuses.Armor;
                        crewDto.TotalSpeed += bonuses.Speed;
                        crewDto.TotalManeuverability += bonuses.Maneuverability;
                        crewDto.TotalHitRate += bonuses.HitRate;
                        crewDto.TotalCriticalHitChance += bonuses.CriticalHitChance;
                        crewDto.TotalCriticalHitMultiplier += bonuses.CriticalHitMultiplier;
                        crewDto.TotalHealingPower += bonuses.HealingPower;
                        crewDto.TotalMaxHull += bonuses.MaxHull;
                        crewDto.TotalTradeCapacity += bonuses.TradeCapacity;
                    }
                }

                return crewDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating crew bonuses for ship {ShipId}", shipId);
                throw;
            }
        }

        #endregion

        #region Crew Hire System

        public async Task<bool> HireCrewAsync(Guid shipId, HireCrewRequestDto request)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships.FindAsync(shipId);
                var crewType = await context.CrewTypes.FindAsync(request.CrewTypeId);

                if (ship == null || crewType == null || !crewType.IsActive)
                {
                    return false;
                }

                var totalCost = await CalculateHireCostAsync(request.CrewTypeId, request.Quantity);
                
                if (ship.Gold < totalCost)
                {
                    return false;
                }

                var result = await AddCrewToShipAsync(shipId, request.CrewTypeId, request.Quantity);
                
                if (result)
                {
                    ship.TrySpendGold(totalCost);
                    await context.SaveChangesAsync();
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error hiring crew for ship {ShipId}", shipId);
                return false;
            }
        }

        public async Task<int> CalculateHireCostAsync(int crewTypeId, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewType = await context.CrewTypes.FindAsync(crewTypeId);
                return crewType?.HireCost * quantity ?? 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating hire cost for crew type {CrewTypeId}", crewTypeId);
                return 0;
            }
        }

        public async Task<bool> FireCrewAsync(Guid shipId, int crewTypeId, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var fireValue = await CalculateFireValueAsync(crewTypeId, quantity);
                var result = await RemoveCrewFromShipAsync(shipId, crewTypeId, quantity);

                if (result && fireValue > 0)
                {
                    var ship = await context.Ships.FindAsync(shipId);
                    if (ship != null)
                    {
                        ship.AddGoldToShip(fireValue);
                        await context.SaveChangesAsync();
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing crew from ship {ShipId}", shipId);
                return false;
            }
        }

        public async Task<int> CalculateFireValueAsync(int crewTypeId, int quantity = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewType = await context.CrewTypes.FindAsync(crewTypeId);
                return (crewType?.HireCost * quantity / 2) ?? 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating fire value for crew type {CrewTypeId}", crewTypeId);
                return 0;
            }
        }

        #endregion

        #region GameServer Support

        public async Task<IEnumerable<ShipCrewDto>> GetCombatReadyCrewAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crew = await context.Ships
                    .Where(s => s.Id == shipId)
                    .SelectMany(s => s.Crew)
                    .Where(c => c.IsActive && c.CanWork())
                    .ToListAsync();

                return crew.Select(MapCrewToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving combat ready crew for ship {ShipId}", shipId);
                throw;
            }
        }

        public async Task<bool> CanHireMoreCrewAsync(Guid shipId, int additionalCrew = 1)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Crew)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null) return false;

                var currentCrewCount = ship.GetTotalCrewCount();
                var maxCrewCapacity = CalculateMaxCrewCapacity(ship.Level, ship.Type);

                return (currentCrewCount + additionalCrew) <= maxCrewCapacity;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking crew capacity for ship {ShipId}", shipId);
                return false;
            }
        }

        public async Task<int> CalculateTotalMonthlySalaryAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var crewInventory = await GetShipCrewInventoryAsync(shipId);
                var totalSalary = 0;

                foreach (var inventory in crewInventory)
                {
                    if (inventory.CrewType != null)
                    {
                        totalSalary += inventory.CrewType.MonthlySalary * inventory.Quantity;
                    }
                }

                return totalSalary;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating total monthly salary for ship {ShipId}", shipId);
                return 0;
            }
        }

        #endregion

        #region Private Helper Methods

        private static CrewTypeDto MapToDto(CrewType crewType)
        {
            return new CrewTypeDto
            {
                Id = crewType.Id,
                Code = crewType.Code,
                Name = crewType.Name,
                Description = crewType.Description,
                Role = crewType.Role,
                Tier = crewType.Tier,
                Rarity = crewType.Rarity,
                HireCost = crewType.HireCost,
                MonthlySalary = crewType.MonthlySalary,
                RequiredLevel = crewType.RequiredLevel,
                MaxSlots = crewType.MaxSlots,
                InventoryStackSize = crewType.InventoryStackSize,
                PropertiesJson = crewType.PropertiesJson,
                RoleDisplayName = crewType.GetRoleDisplayName(),
                RarityDisplayName = crewType.GetRarityDisplayName(),
                FullDescription = crewType.GetFullDescription(),
                CreatedAt = crewType.CreatedAt,
                UpdatedAt = crewType.UpdatedAt,
                IsActive = crewType.IsActive
            };
        }

        private static ShipCrewInventoryDto MapToDto(ShipCrewInventory inventory)
        {
            return new ShipCrewInventoryDto
            {
                Id = inventory.Id,
                ShipId = inventory.ShipId,
                CrewTypeId = inventory.CrewTypeId,
                Quantity = inventory.Quantity,
                CrewType = inventory.CrewType == null ? null : MapToDto(inventory.CrewType),
                CanBeUsed = inventory.CanBeUsed(),
                AvailableQuantity = inventory.GetAvailableQuantity(),
                DisplayInfo = inventory.GetDisplayInfo(),
                FillRatio = inventory.GetFillRatio(),
                RemainingSpace = inventory.GetRemainingSpace(),
                CreatedAt = inventory.CreatedAt,
                UpdatedAt = inventory.UpdatedAt
            };
        }

        private static ShipCrewDto MapCrewToDto(ShipCrew crew)
        {
            return new ShipCrewDto
            {
                Id = crew.Id,
                Name = crew.Name,
                Role = crew.Role,
                ShipId = crew.ShipId,
                Level = crew.Level,
                Experience = crew.Experience,
                ExperienceToNextLevel = crew.ExperienceToNextLevel,
                CanLevelUp = crew.CanLevelUp,
                Loyalty = crew.Loyalty,
                Salary = crew.Salary,
                Morale = crew.Morale,
                Fatigue = crew.Fatigue,
                PropertiesJson = crew.PropertiesJson,
                HiredAt = crew.HiredAt,
                LastWorkedAt = crew.LastWorkedAt,
                IsActive = crew.IsActive,
                IsOnDuty = crew.IsOnDuty,
                IsInjured = crew.IsInjured,
                CanWork = crew.CanWork(),
                Efficiency = crew.CalculateEfficiency(),
                RoleDisplayName = crew.GetRoleDisplayName()
            };
        }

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