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
                    // Standard Cannonballs (120001-120099)
                    CannonballType.CreateStandardIron(),
                    CreateStandardSteel(),
                    CreateStandardBronze(),

                    // Heavy Cannonballs (120101-120199)
                    CannonballType.CreateHeavyIron(),
                    CreateHeavySteel(),
                    CreateArmorPiercing(),

                    // Special Effect Cannonballs (121001-121099)
                    CannonballType.CreateIncendiary(),
                    CreateExplosive(),
                    CannonballType.CreateShrapnel(),
                    CannonballType.CreateLightning(),
                    CreateIce(),
                    CreatePoison(),

                    // Legendary Cannonballs (122001-122099)
                    CannonballType.CreateDragonsBreath(),
                    CreateKrakenBane(),
                    CreateStormCaller(),
                    CreateSoulReaper()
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

        #region Factory Methods for Additional Cannonball Types

        /// <summary>
        /// Standard Steel Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateStandardSteel()
        {
            var cannonball = new CannonballType(
                CannonballCodes.STANDARD_STEEL,
                "Standard Steel Cannonball",
                "Improved steel cannonball with better damage than iron"
            );

            cannonball.UpdateStats(65, 2f, 2f, 1f);
            cannonball.UpdatePricing(150, 75);
            cannonball.UpdateRequirements(3, ItemRarity.Common);
            cannonball.UpdateStacking(100, 2);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"explosion_small\", \"trailEffect\": \"steel_trail\"}");

            return cannonball;
        }

        /// <summary>
        /// Standard Bronze Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateStandardBronze()
        {
            var cannonball = new CannonballType(
                CannonballCodes.STANDARD_BRONZE,
                "Standard Bronze Cannonball",
                "Ancient bronze cannonball with reliable performance"
            );

            cannonball.UpdateStats(45, 0f, 5f, 0f);
            cannonball.UpdatePricing(80, 40);
            cannonball.UpdateRequirements(1, ItemRarity.Common);
            cannonball.UpdateStacking(120, 2);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"explosion_small\", \"trailEffect\": \"bronze_trail\"}");

            return cannonball;
        }

        /// <summary>
        /// Heavy Steel Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateHeavySteel()
        {
            var cannonball = new CannonballType(
                CannonballCodes.HEAVY_STEEL,
                "Heavy Steel Cannonball",
                "Reinforced steel cannonball for maximum impact"
            );

            cannonball.UpdateStats(140, 12f, 8f, 3f);
            cannonball.UpdatePricing(280, 140);
            cannonball.UpdateRequirements(7, ItemRarity.Rare);
            cannonball.UpdateStacking(40, 5);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"explosion_medium\", \"trailEffect\": \"heavy_steel_trail\", \"armorPiercing\": 30}");

            return cannonball;
        }

        /// <summary>
        /// Armor Piercing Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateArmorPiercing()
        {
            var cannonball = new CannonballType(
                CannonballCodes.ARMOR_PIERCING,
                "Armor Piercing Cannonball",
                "Specialized cannonball designed to penetrate heavy armor"
            );

            cannonball.UpdateStats(100, 8f, 10f, 5f);
            cannonball.UpdatePricing(320, 160);
            cannonball.UpdateRequirements(10, ItemRarity.Rare);
            cannonball.UpdateStacking(35, 4);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"armor_pierce_explosion\", \"trailEffect\": \"piercing_trail\", \"armorPiercing\": 50, \"ignoreArmor\": 0.3}");

            return cannonball;
        }

        /// <summary>
        /// Explosive Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateExplosive()
        {
            var cannonball = new CannonballType(
                CannonballCodes.EXPLOSIVE,
                "Explosive Cannonball",
                "High-explosive cannonball with area damage"
            );

            cannonball.UpdateStats(70, 0f, 0f, 8f);
            cannonball.UpdatePricing(400, 200);
            cannonball.UpdateRequirements(12, ItemRarity.Epic);
            cannonball.UpdateStacking(20, 4);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"huge_explosion\", \"trailEffect\": \"explosive_trail\", \"areaRadius\": 12, \"areaDamage\": 40}");

            return cannonball;
        }

        /// <summary>
        /// Ice Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateIce()
        {
            var cannonball = new CannonballType(
                CannonballCodes.ICE,
                "Ice Cannonball",
                "Frozen cannonball that slows enemies on impact"
            );

            cannonball.UpdateStats(55, 3f, 8f, 2f);
            cannonball.UpdatePricing(250, 125);
            cannonball.UpdateRequirements(6, ItemRarity.Rare);
            cannonball.UpdateStacking(50, 2);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"ice_explosion\", \"trailEffect\": \"ice_trail\", \"slowEffect\": 0.5, \"slowDuration\": 8, \"freezeChance\": 0.1}");

            return cannonball;
        }

        /// <summary>
        /// Poison Cannonball oluşturur
        /// </summary>
        private static CannonballType CreatePoison()
        {
            var cannonball = new CannonballType(
                CannonballCodes.POISON,
                "Poison Cannonball",
                "Toxic cannonball that deals poison damage over time"
            );

            cannonball.UpdateStats(40, 0f, 5f, 3f);
            cannonball.UpdatePricing(300, 150);
            cannonball.UpdateRequirements(9, ItemRarity.Epic);
            cannonball.UpdateStacking(40, 3);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"poison_explosion\", \"trailEffect\": \"poison_trail\", \"poisonDamage\": 15, \"poisonDuration\": 12, \"poisonTicks\": 6}");

            return cannonball;
        }

        /// <summary>
        /// Kraken Bane Legendary Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateKrakenBane()
        {
            var cannonball = new CannonballType(
                CannonballCodes.KRAKEN_BANE,
                "Kraken Bane Cannonball",
                "Legendary cannonball forged to slay sea monsters"
            );

            cannonball.UpdateStats(180, 20f, 12f, 15f);
            cannonball.UpdatePricing(800, 400);
            cannonball.UpdateRequirements(18, ItemRarity.Legendary);
            cannonball.UpdateStacking(12, 6);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"kraken_bane_explosion\", \"trailEffect\": \"tentacle_trail\", \"monsterDamageBonus\": 2.0, \"waterDamage\": 80, \"knockback\": 15}");

            return cannonball;
        }

        /// <summary>
        /// Storm Caller Legendary Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateStormCaller()
        {
            var cannonball = new CannonballType(
                CannonballCodes.STORM_CALLER,
                "Storm Caller Cannonball",
                "Legendary cannonball that summons lightning storms"
            );

            cannonball.UpdateStats(150, 15f, 20f, 25f);
            cannonball.UpdatePricing(1200, 600);
            cannonball.UpdateRequirements(22, ItemRarity.Legendary);
            cannonball.UpdateStacking(8, 4);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"storm_explosion\", \"trailEffect\": \"storm_trail\", \"lightningStrikes\": 5, \"stormRadius\": 20, \"stormDuration\": 10}");

            return cannonball;
        }

        /// <summary>
        /// Soul Reaper Legendary Cannonball oluşturur
        /// </summary>
        private static CannonballType CreateSoulReaper()
        {
            var cannonball = new CannonballType(
                CannonballCodes.SOUL_REAPER,
                "Soul Reaper Cannonball",
                "Legendary dark cannonball that harvests enemy souls"
            );

            cannonball.UpdateStats(160, 18f, 25f, 30f);
            cannonball.UpdatePricing(1500, 750);
            cannonball.UpdateRequirements(25, ItemRarity.Legendary);
            cannonball.UpdateStacking(5, 3);
            cannonball.UpdateSpecialEffects("{\"impactEffect\": \"soul_reaper_explosion\", \"trailEffect\": \"dark_soul_trail\", \"lifeSteal\": 0.5, \"soulDamage\": 100, \"fearEffect\": 5}");

            return cannonball;
        }

        #endregion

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
                    { CannonballCodes.STANDARD_IRON, 100 },
                    { CannonballCodes.HEAVY_IRON, 50 },
                    { CannonballCodes.INCENDIARY, 25 },
                    { CannonballCodes.LIGHTNING, 15 },
                    { CannonballCodes.SHRAPNEL, 30 }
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