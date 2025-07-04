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
                var existingCannonballs = await context.CannonballTypes.ToListAsync();
                
                if (existingCannonballs.Count != 0)
                {
                    logger.LogInformation("✅ Cannonball tipleri zaten mevcut ({Count} adet), seed atlanıyor", existingCannonballs.Count);
                    return;
                }

                var cannonballTypes = new List<CannonballType>
                {
                    // Yaygın Gülleler (Common - 120001-120099)
                    CannonballType.CreateStoneCannonball(),
                    CannonballType.CreateIronCannonball(),

                    // Nadir Gülleler (Rare - 121001-121099)
                    CannonballType.CreateArmorPiercing(),
                    CannonballType.CreateChainShot(),
                    CannonballType.CreatePoisonBall(),
                    CannonballType.CreateFireBall(),
                    CannonballType.CreateIceBall(),
                    CannonballType.CreateShockBall(),
                    CannonballType.CreateMysticBall(),
                    CannonballType.CreateLightBall(),
                    CannonballType.CreateDarkBall(),

                    // Efsane Gülleler (Epic - 122001-122099)
                    CannonballType.CreateSpikedBall(),
                    CannonballType.CreateDevastatingBall(),
                    CannonballType.CreateShrapnelBall()
                };

                context.CannonballTypes.AddRange(cannonballTypes);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ {Count} adet cannonball tipi başarıyla seed edildi!", cannonballTypes.Count);

                // Log details for verification
                foreach (var cannonball in cannonballTypes)
                {
                    logger.LogDebug("📦 Cannonball: {Name} (Code: {Code}, Damage: {Damage}, Price: {Price})", 
                        cannonball.Name, cannonball.Code, cannonball.BaseDamage, cannonball.PurchasePrice);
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
                    .Include(s => s.CannonballInventory)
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
                    var cannonballType = await context.CannonballTypes
                        .FirstOrDefaultAsync(ct => ct.Code == cannonballTypeCode);

                    if (cannonballType != null)
                    {
                        ship.AddCannonballs(cannonballType.Id, quantity);
                        logger.LogDebug("📦 Test cannonball eklendi: {Name} x{Quantity}", cannonballType.Name, quantity);
                    }
                }

                // İlk cannonball'ı aktif yap
                var firstCannonball = ship.GetAvailableCannonballs().FirstOrDefault();
                if (firstCannonball != null)
                {
                    ship.SetActiveCannonball(firstCannonball.CannonballTypeId);
                    logger.LogInformation("🎯 Aktif cannonball ayarlandı: {CannonballName}", firstCannonball.CannonballType?.Name);
                }

                await context.SaveChangesAsync();
                logger.LogInformation("✅ Test cannonball'ları başarıyla eklendi!");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Test cannonball ekleme sırasında hata oluştu!");
                throw;
            }
        }
    }
} 