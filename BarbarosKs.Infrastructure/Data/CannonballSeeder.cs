using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Infrastructure.Data
{
    /// <summary>
    /// Cannonball tiplerini seed eden service
    /// Oyun başlangıcında 12 farklı cannonball tipini database'e ekler
    /// </summary>
    public static class CannonballSeeder
    {
        /// <summary>
        /// Tüm cannonball tiplerini seed eder
        /// </summary>
        public static async Task SeedCannonballTypesAsync(GameDbContext context, ILogger logger)
        {
            try
            {
                logger.LogInformation("🔄 Cannonball seed işlemi başlatılıyor...");

                // Var olan cannonball'ları kontrol et
                var existingCannonballs = await context.Cannonballs.ToListAsync();
                
                if (existingCannonballs.Count != 0)
                {
                    logger.LogInformation("✅ Cannonball tipleri zaten mevcut ({Count} adet), seed atlanıyor", existingCannonballs.Count);
                    return;
                }
                
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Cannonball seed işlemi sırasında hata oluştu!");
                throw;
            }
        }


        /// <summary>
        /// Specific ship'e test cannonball'ları ekler (development için)
        /// </summary>
        public static async Task SeedTestCannonballsToShipAsync(GameDbContext context, Guid shipId, ILogger logger)
        {
            try
            {
                logger.LogInformation("🔄 Test cannonball'ları ship'e ekleniyor: {ShipId}", shipId);

                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .ThenInclude(i => i.Item)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return;
                }

                // Test için çeşitli cannonball'ları ekle
                var testCannonballs = new Dictionary<int, int>
                {
                    { CannonballCodes.STONE_CANNONBALL, 200 },
                    { CannonballCodes.IRON_CANNONBALL, 150 },
                    { CannonballCodes.ARMOR_PIERCING, 75 },
                    { CannonballCodes.FIRE_BALL, 50 },
                    { CannonballCodes.SHOCK_BALL, 25 },
                    { CannonballCodes.SPIKED_BALL, 15 },
                    { CannonballCodes.SHRAPNEL_BALL, 10 }
                };

                foreach (var (cannonballTypeCode, quantity) in testCannonballs)
                {
                    var cannonballType = await context.Cannonballs
                        .FirstOrDefaultAsync(ct => ct.Code == cannonballTypeCode);

                }
               
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Test cannonball ekleme sırasında hata oluştu!");
                throw;
            }
        }
    }
}