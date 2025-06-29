using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using BarbarosKs.core.DTOs;

namespace BarbarosKs.Infrastructure.Services
{
    public class PlayerService(GameDbContext context) : IPlayerService
    {
        public async Task<CharacterSelectionDto?> GetCharacterSelectionDataAsync(Guid accountId)
        {
            // Hesaba bağlı oyuncu karakterini ve o oyuncuya bağlı gemileri tek bir sorguda çekiyoruz.
            var player = await context.Players
                .Include(p => p.Ships).Include(player => player.ActiveShip) // Oyuncunun gemilerini de sorguya dahil et.
                .FirstOrDefaultAsync(p => p.AccountId == accountId);

            if (player == null)
            {
                return null; // Bu hesaba ait bir oyuncu karakteri henüz oluşturulmamış.
            }

            // Entity'leri DTO'lara dönüştürüyoruz.
            // Bu dönüşüm için AutoMapper kütüphanesi şiddetle tavsiye edilir. Şimdilik manuel yapıyoruz.
            
            var playerProfileDto = new PlayerDto
            {
                Id = player.Id,
                Username = player.Username,
                Level = player.Level,
                Experience = player.Experience,
                IsOnline = player.IsOnline,
                ActiveShip = player.ActiveShip != null
                    ? new ShipSummaryDto
                    {
                        Id = player.ActiveShip.Id,
                        Name = player.ActiveShip.Name,
                        Level = player.ActiveShip.Level,
                        IsActive = player.ActiveShip.IsActive
                    }
                    : null,
                LastKnownLocation = player.LastKnownLocation,
                
            };

            var shipSummaryDtos = player.Ships.Select(ship => new ShipSummaryDto
            {
                Id = ship.Id,
                Name = ship.Name,
                Level = ship.Level,
                IsActive = ship.IsActive
            }).ToList();
            
            var characterSelectionData = new CharacterSelectionDto
            {
                PlayerProfile = playerProfileDto,
                Ships = shipSummaryDtos
            };

            return characterSelectionData;
        }
    }
}