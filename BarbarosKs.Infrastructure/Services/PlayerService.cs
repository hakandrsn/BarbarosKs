using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Shared.DTOs.DTOs;

namespace BarbarosKs.Infrastructure.Services
{
    public class PlayerService(GameDbContext context, ILogger<PlayerService> logger) : IPlayerService
    {
        /// <summary>
        /// Belirtilen hesaba ait oyuncunun profilini ve sahip olduğu tüm gemilerin özet listesini getirir.
        /// </summary>
        public async Task<CharacterSelectionDto?> GetCharacterSelectionDataAsync(Guid accountId)
        {
            logger.LogInformation("Karakter verisi çekiliyor: AccountId={AccountId}", accountId);

            // Hesaba bağlı oyuncu karakterini ve o oyuncuya bağlı gemileri tek bir sorguda,
            // verimli bir şekilde çekiyoruz (Eager Loading).
            var player = await context.Players
                .AsNoTracking() // Sadece veri okuyacağımız için performansı artırır.
                .Include(p => p.Ships)
                .FirstOrDefaultAsync(p => p.AccountId == accountId);

            if (player == null)
            {
                return null; // Bu hesaba ait bir oyuncu karakteri henüz oluşturulmamış.
            }

            // Entity'leri DTO'lara dönüştürüyoruz.
            // Bu dönüşüm için AutoMapper kütüphanesi şiddetle tavsiye edilir. Şimdilik manuel yapıyoruz.

            // DİKKAT: Burada PlayerDto değil, daha zengin olan PlayerProfileDto kullanıyoruz.
            var playerProfileDto = new PlayerProfileDto
            {
                Id = player.Id,
                Username = player.Username,
                AvatarUrl = player.AvatarUrl,
                StatusMessage = player.StatusMessage,
                
            };

            var shipSummaryDtos = player.Ships.Select(ship => new ShipSummaryDto
            {
                Id = ship.Id,
                Name = ship.Name,
                Level = ship.Level,
                IsActive = ship.IsActive
            }).ToList();

            return new CharacterSelectionDto
            {
                PlayerProfile = playerProfileDto,
                Ships = shipSummaryDtos
            };
        }

        /// <summary>
        /// Bir oyuncunun sahip olduğu belirli bir geminin tüm detaylarını getirir.
        /// </summary>
        public async Task<ShipDetailDto?> GetShipDetailsAsync(Guid accountId, Guid shipId)
        {
            // Güvenlik kontrolü: İstenen geminin, isteği yapan oyuncuya ait olduğunu doğruluyoruz.
            var ship = await context.Ships
                .AsNoTracking()
                // Gerekirse geminin envanteri, mürettebatı gibi diğer detayları da Include edebiliriz.
                // .Include(s => s.Inventory) 
                .FirstOrDefaultAsync(s => s.Id == shipId && s.Player.AccountId == accountId);

            if (ship == null)
            {
                return null; // Gemi bulunamadı veya bu oyuncuya ait değil.
            }

            // Entity'yi tam detaylı ShipDto'ya dönüştür.
            return new ShipDetailDto
            {
                Id = ship.Id,
                Name = ship.Name,
                CurrentHull = ship.CurrentHull,
                MaxHull = ship.MaxHull, // BaseHullDurability'yi Max olarak kullanıyoruz
                Level = ship.Level,
                Experience = ship.Experience,
                RequiredExperienceForNextLevel = ship.RequiredExperienceForNextLevel,
                Gold = ship.Gold,
            };
        }

        /// <summary>
        /// Oyuncunun oyuna giriş yapacağı aktif gemiyi ayarlar.
        /// </summary>
        public async Task<bool> SetActiveShipAsync(Guid accountId, Guid shipId)
        {
            // Önce oyuncuyu ve TÜM gemilerini tek seferde çekiyoruz.
            var player = await context.Players
                .Include(p => p.Ships)
                .FirstOrDefaultAsync(p => p.AccountId == accountId);

            if (player == null) return false; // Oyuncu bulunamadı.

            // Seçilen geminin gerçekten bu oyuncuya ait olup olmadığını kontrol et.
            var targetShip = player.Ships.FirstOrDefault(s => s.Id == shipId);
            if (targetShip == null)
            {
                return false; // Oyuncunun böyle bir gemisi yok.
            }

            // Entity'deki ilgili metodu çağırarak aktif gemiyi ayarla.
            // Bu metot, ActiveShipId'yi ve ActiveShip nesnesini günceller.
            player.SetActiveShip(targetShip.Id);

            // Tüm gemilerin IsActive durumunu da güncelleyelim.
            foreach (var ship in player.Ships)
            {
                // Sadece targetShip'in IsActive'i true, diğerlerininki false olmalı.
                // Gemi entity'nize bir `SetIsActive(bool)` metodu eklemek en temizi olur.
                // Şimdilik doğrudan property'yi set ettiğimizi varsayalım:
                // ship.IsActive = (ship.Id == shipId);
            }

            // Değişiklikleri veritabanına kaydet.
            await context.SaveChangesAsync();
            return true;
        }
    }
}