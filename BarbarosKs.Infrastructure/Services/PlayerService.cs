using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Numerics;

namespace BarbarosKs.Infrastructure.Services
{
    public class PlayerService(
        GameDbContext context,
        ILogger<PlayerService> logger) : IPlayerService
    {
        /// <summary>
        /// Bir hesaba bağlı tüm gemileri, gemi seçim ekranı için özet DTO olarak getirir.
        /// </summary>
        public async Task<List<PlayerShipListDto>> GetShipsForAccountAsync(Guid accountId)
        {
            var ships = await context.Ships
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

            return ships;
        }

        /// <summary>
        /// Bir oyuncunun sahip olduğu belirli bir geminin tüm detaylarını getirir.
        /// </summary>
        public async Task<ShipDetailDto?> GetShipDetailsAsync(Guid accountId, Guid shipId)
        {
            // PERFORMANS: .Include() yerine .Select() ile doğrudan DTO'ya projeksiyon yapıyoruz.
            // Bu, veritabanından sadece ihtiyaç duyulan verilerin çekilmesini sağlar.
            return await context.Ships
                .AsNoTracking()
                .Where(s => s.Id == shipId && s.AccountId == accountId) // Güvenlik kontrolü
                .Select(ship => MapShipToDetailDto(ship))
                .FirstOrDefaultAsync();
        }


        /// <summary>
        /// Oyuncunun oyuna giriş yapacağı aktif gemiyi ayarlar.
        /// </summary>
        public async Task<Ship?> SetActiveShipAsync(Guid accountId, Guid shipId)
        {
            // Bu metodun mevcut hali, DDD prensiplerine uygun olarak Player entity'si üzerinden
            // işlem yaptığı için zaten oldukça iyi. Sadece loglamayı ve hata yönetimini standart hale getirebiliriz.
            try
            {
                var player = await context.Players
                    .Include(p => p.Ships)
                    .FirstOrDefaultAsync(p => p.AccountId == accountId);

                if (player == null)
                {
                    logger.LogWarning("Player not found for AccountId: {AccountId}", accountId);
                    return null;
                }

                // İş mantığını Entity'nin kendisine devrediyoruz.
                player.SetActiveShip(shipId);

                await context.SaveChangesAsync();

                logger.LogInformation("Active ship set for AccountId: {AccountId}, ShipId: {ShipId}", accountId,
                    shipId);
                return player.Ships.First(s => s.Id == shipId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error setting active ship for AccountId: {AccountId}, ShipId: {ShipId}", accountId,
                    shipId);
                return null;
            }
        }

        /// <summary>
        /// Sadece ID ile gemi detaylarını getirir (sahiplik kontrolü yapmaz).
        /// Genellikle sunucular arası iç iletişim için kullanılır.
        /// </summary>
        public async Task<ShipDetailDto?> GetShipDetailsByIdAsync(Guid shipId)
        {
            // PERFORMANS: Bu metod da .Select() projeksiyonunu kullanır.
            return await context.Ships
                .AsNoTracking()
                .Where(s => s.Id == shipId)
                .Select(ship => MapShipToDetailDto(ship))
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Bir hesaba bağlı gemi sayısını döndürür. (YENİ METOD)
        /// </summary>
        public async Task<int> GetShipCountAsync(Guid accountId)
        {
            // PERFORMANS: Doğrudan Ships tablosunda, AccountId'si eşleşen gemileri sayar.
            return await context.Ships.CountAsync(s => s.AccountId == accountId);
        }

        public async Task<ShipDetailDto?> CreateShipAsync(CreateShipRequestDto createShipRequestDto, Guid accountId)
        {
            try
            {
                var player = await context.Players
                    .FirstOrDefaultAsync(p => p.AccountId == accountId);

                if (player == null)
                {
                    logger.LogWarning("Player not found for AccountId: {AccountId} while trying to create a ship.",
                        accountId);
                    return null;
                }

                // DÜZELTME: Gemi oluşturmadan ÖNCE, bu oyuncunun zaten bu isimde bir gemisi var mı diye kontrol et.
                var shipNameExists =
                    await context.Ships.AnyAsync(s => s.PlayerId == player.Id && s.Name == createShipRequestDto.ShipName);
                if (shipNameExists)
                {
                    // Eğer varsa, iş kuralı hatası fırlat. Bu, Controller tarafından yakalanıp 400 Bad Request'e çevrilecek.
                    throw new InvalidOperationException($"'{createShipRequestDto.ShipName}' isminde bir geminiz zaten var.");
                }

                var newShip = player.AddShip(createShipRequestDto.ShipName, createShipRequestDto.ShipType);

                await context.Ships.AddAsync(newShip);

                await context.SaveChangesAsync();

                logger.LogInformation("New ship created. ShipId: {ShipId}, AccountId: {AccountId}", newShip.Id,
                    accountId);

                var shipDetails = await GetShipDetailsByIdAsync(newShip.Id);
                return shipDetails;
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning("Could not create ship for AccountId {AccountId}: {Message}", accountId, ex.Message);
                throw; // Controller'ın yakalaması için hatayı yeniden fırlat.
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating ship for AccountId: {AccountId}", accountId);
                return null;
            }
        }

        // Respawn lojigi manager'a taşındı. Interface gereği imza korunuyor.
        public Task<ShipRespawnResultDto?> RespawnShipAsync(Guid accountId, Guid shipId) => Task.FromResult<ShipRespawnResultDto?>(null);

        /// <summary>
        /// Ship entity'sini ShipDetailDto'ya dönüştüren merkezi bir yardımcı metod.
        /// </summary>
        private static ShipDetailDto MapShipToDetailDto(Ship ship)
        {
            return new ShipDetailDto
            {
                // Temel Bilgiler
                ShipId = ship.Id,
                ShipName = ship.Name,
                Level = ship.Level,
                Experience = ship.Experience,
                RequiredExperienceForNextLevel = ship.RequiredExperienceForNextLevel,
                ShipType = ship.Type,

                // Anlık Durum
                CurrentHull = ship.CurrentHull,
                MaxHull = ship.MaxHull,
                CurrentVigor = ship.CurrentVigor,
                MaxVigor = ship.MaxVigor,

                // Para
                Gold = ship.Gold,
                Silver = ship.Silver,

                // Temel Savaş Statları
                AttackPower = ship.AttackPower,
                Armor = ship.Armor,
                Speed = ship.Speed,
                Maneuverability = ship.Maneuverability,
                HitRate = ship.HitRate,
                CriticalHitChance = ship.CriticalHitChance,
                CriticalHitMultiplier = ship.CriticalHitMultiplier
            };
        }
    }
}