using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;

using static BarbarosKs.Shared.Enums.CrewCodes;

namespace BarbarosKs.Infrastructure.Data
{
    /// <summary>
    /// Crew tiplerini veritabanına seed eden sınıf
    /// Tüm crew rollerini 5 farklı tier'da oluşturur
    /// </summary>
    public static class CrewSeeder
    {
        /// <summary>
        /// Tüm crew tiplerini veritabanına ekler
        /// </summary>
        public static async Task SeedCrewTypesAsync(GameDbContext context)
        {
            // Duplicate crew'ları temizlemek için
            await CleanupDuplicateCrewsAsync(context);
            
            // Eğer crew types tablosunda veri varsa seeding yapma
            if (await context.CrewTypes.AnyAsync())
            {
                return;
            }

            var crewTypes = new List<CrewType>();


            // Veritabanına ekle
            await context.CrewTypes.AddRangeAsync(crewTypes);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Duplicate crew'ları temizler
        /// </summary>
        private static async Task CleanupDuplicateCrewsAsync(GameDbContext context)
        {
            // Duplicate kodları temizle
            var duplicateCodes = await context.CrewTypes
                .GroupBy(c => c.Code)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToListAsync();

            foreach (var code in duplicateCodes)
            {
                var duplicates = await context.CrewTypes
                    .Where(c => c.Code == code)
                    .OrderBy(c => c.Id)
                    .ToListAsync();

                // İlk kaydı koru, diğerlerini sil
                context.CrewTypes.RemoveRange(duplicates.Skip(1));
            }

            await context.SaveChangesAsync();
        }

     

        #region Test Method - Test için crew'ları gemiye ekler

        /// <summary>
        /// Test için belirli crew'ları gemilere ekler
        /// </summary>
        public static async Task SeedTestCrewInventoryAsync(GameDbContext context, Guid testShipId)
        {
            // Önce mevcut inventory'yi temizle
            var existingInventory = await context.ShipCrewInventories
                .Where(sci => sci.ShipId == testShipId)
                .ToListAsync();
            
            context.ShipCrewInventories.RemoveRange(existingInventory);
            
            // Test için çeşitli crew'ları ekle
            var testCrews = new Dictionary<int, int>
            {
                { CrewCodes.GUNNER_NOVICE, 5 },
                { CrewCodes.GUNNER_EXPERIENCED, 3 },
                { CrewCodes.ENGINEER_NOVICE, 2 },
                { CrewCodes.ENGINEER_EXPERIENCED, 1 },
                { CrewCodes.DOCTOR_NOVICE, 2 },
                { CrewCodes.COOK_NOVICE, 3 },
                { CrewCodes.NAVIGATOR_EXPERIENCED, 1 },
                { CrewCodes.CARPENTER_NOVICE, 2 },
                { CrewCodes.LOOKOUT_NOVICE, 4 },
                { CrewCodes.SAILOR_NOVICE, 10 },
                { CrewCodes.SAILOR_EXPERIENCED, 5 }
            };

            var crewInventories = new List<ShipCrewInventory>();
            
            foreach (var (crewCode, quantity) in testCrews)
            {
                var crewType = await context.CrewTypes
                    .FirstOrDefaultAsync(ct => ct.Code == crewCode);
                
                if (crewType != null)
                {
                    crewInventories.Add(new ShipCrewInventory(testShipId, crewType.Id, quantity));
                }
            }

            await context.ShipCrewInventories.AddRangeAsync(crewInventories);
            await context.SaveChangesAsync();
        }

        #endregion
    }
} 