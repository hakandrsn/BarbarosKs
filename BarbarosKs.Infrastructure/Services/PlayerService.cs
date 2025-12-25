using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Infrastructure.Factories;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.V2Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.Infrastructure.Services
{
    public class PlayerService(
        GameDbContext context,
        ShipFactory shipFactory,
        ILogger<PlayerService> logger) : IPlayerService
    {
        // --- LİSTELEME ---
        public async Task<List<PlayerShipListDto>> GetShipsForAccountAsync(Guid accountId)
        {
            // Liste ekranı için hafif DTO kullanmaya devam edebiliriz veya 
            // burayı da ShipDataDto yapabilirsin. Performans için ListDto kalması iyidir.
            return await context.Ships
                .AsNoTracking()
                .Where(s => s.AccountId == accountId)
                .Select(s => new PlayerShipListDto
                {
                    ShipId = s.Id,
                    ShipName = s.Name,
                    Level = s.Level,
                    ShipType = s.Type,
                    IsActive = s.IsActive
                })
                .ToListAsync();
        }

        // --- DETAY GETİRME (ShipDataDto) ---
        public async Task<ShipDataDto?> GetShipDetailsAsync(Guid accountId, Guid shipId)
        {
            var ship = await context.Ships
                .AsNoTracking()
                // Envanteri de çekmek istersen Include eklemelisin:
                // .Include(s => s.Inventory) 
                .FirstOrDefaultAsync(s => s.Id == shipId && s.AccountId == accountId);

            return ship == null ? null : MapToShipDataDto(ship);
        }

        public async Task<ShipDataDto?> GetShipDetailsByIdAsync(Guid shipId)
        {
            var ship = await context.Ships
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == shipId);

            return ship == null ? null : MapToShipDataDto(ship);
        }

        // --- GEMİ OLUŞTURMA (ShipDataDto Döner) ---
        public async Task<ShipDataDto?> CreateShipAsync(CreateShipRequestDto dto, Guid accountId)
        {
            try
            {
                var player = await context.Players.FirstOrDefaultAsync(p => p.AccountId == accountId);
                if (player == null) return null;

                if (await context.Ships.AnyAsync(s => s.PlayerId == player.Id && s.Name == dto.ShipName))
                    throw new InvalidOperationException($"'{dto.ShipName}' isminde bir geminiz zaten var.");

                // Factory ile oluştur
                var newShip = await shipFactory.CreateShipAsync(dto.ShipType, dto.ShipName, player.Id, accountId);

                context.Ships.Add(newShip);
                await context.SaveChangesAsync();

                // Geriye ful data dön
                return MapToShipDataDto(newShip);
            }
            catch (InvalidOperationException) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gemi oluşturulamadı.");
                return null;
            }
        }

        // --- DİĞER METODLAR ---
        public async Task<int> GetShipCountAsync(Guid accountId) => 
            await context.Ships.CountAsync(s => s.AccountId == accountId);

        public async Task<Ship?> SetActiveShipAsync(Guid accountId, Guid shipId)
        {
            // ... (Aynı kalacak) ...
             try
            {
                var player = await context.Players
                    .Include(p => p.Ships)
                    .FirstOrDefaultAsync(p => p.AccountId == accountId);

                if (player == null) return null;

                player.SetActiveShip(shipId);
                await context.SaveChangesAsync();
                return player.Ships.First(s => s.Id == shipId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Active ship error");
                return null;
            }
        }
        
        public Task<ShipRespawnResultDto?> RespawnShipAsync(Guid accountId, Guid shipId) => Task.FromResult<ShipRespawnResultDto?>(null);


        // --- MAPPER (GÜNCELLENDİ) ---
        private static ShipDataDto MapToShipDataDto(Ship ship)
        {
            // Not: Inventory ve Crew listeleri için ayrı bir mapping gerekebilir.
            // Şimdilik boş liste olarak başlatıyoruz.
            
            return new ShipDataDto
            {
                Id = ship.Id,
                Name = ship.Name,
                Type = ship.Type,
                AccountId = ship.AccountId,
                
                Level = ship.Level,
                Experience = ship.Experience,
                ExperienceToNextLevel = ship.RequiredExperienceForNextLevel,
                
                CurrentHull = ship.CurrentHull,
                MaxHull = ship.MaxHull,
                CurrentVigor = ship.CurrentVigor,
                MaxVigor = ship.MaxVigor,
                IsDocked = ship.IsDocked,
                IsSinking = ship.IsSinking,
                
                Gold = ship.Gold,
                Silver = ship.Silver,
                
                PositionX = ship.PositionX,
                PositionY = ship.PositionY,
                PositionZ = ship.PositionZ,
                RotationY = ship.RotationY,
                
                // Statlar
                AttackPower = ship.AttackPower,
                Speed = ship.Speed,
                Range = ship.Range,
                Cooldown = ship.Cooldown,
                Armor = ship.Armor,
                Maneuverability = ship.Maneuverability,
                
                HitRate = ship.HitRate,
                CriticalHitChance = ship.CriticalHitChance,
                CriticalHitMultiplier = ship.CriticalHitMultiplier,
                DodgeChance = ship.DodgeChance,
                
                SkillPower = ship.SkillPower,
                SkillCooldownReduction = ship.SkillCooldownReduction,
                HealingPower = ship.HealingPower,
                HealingHitRate = ship.HealingHitRate,
                HealingCriticalChance = ship.HealingCriticalChance,
                HealingCriticalMultiplier = ship.HealingCriticalMultiplier,
                HealingRange = ship.HealingRange,
                
                TradeCapacity = ship.TradeCapacity,
                ExplorationRange = ship.ExplorationRange,
                
                ActiveCannonballItemId = ship.ActiveCannonballCode,
                
                // Inventory ve CrewMapping buraya eklenebilir
                Inventory = new List<InventoryDto>(), 
                CrewSlots = new List<CrewSlotDto>()
            };
        }
    }
}