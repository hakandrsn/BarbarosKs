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

            // Tüm crew tiplerini oluştur
            crewTypes.AddRange(CreateGunnerCrews());
            crewTypes.AddRange(CreateEngineerCrews());
            crewTypes.AddRange(CreateDoctorCrews());
            crewTypes.AddRange(CreateCookCrews());
            crewTypes.AddRange(CreateNavigatorCrews());
            crewTypes.AddRange(CreateCarpenterCrews());
            crewTypes.AddRange(CreateLookoutCrews());
            crewTypes.AddRange(CreateQuartermasterCrews());
            crewTypes.AddRange(CreateSailorCrews());
            crewTypes.AddRange(CreateCaptainCrews());
            crewTypes.AddRange(CreateFirstMateCrews());
            crewTypes.AddRange(CreateSurgeonCrews());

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

        #region Gunner Crews - Topçu

        /// <summary>
        /// Topçu crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateGunnerCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.GUNNER_NOVICE, CrewRole.Gunner,
                    "Acemi Topçu", "Yeni başlayan topçu. Temel top atışı becerileri."),
                
                CrewType.CreateExperienced(CrewCodes.GUNNER_EXPERIENCED, CrewRole.Gunner,
                    "Deneyimli Topçu", "Savaş tecrübesi olan topçu. Gelişmiş atış yeteneği."),
                
                CrewType.CreateExpert(CrewCodes.GUNNER_EXPERT, CrewRole.Gunner,
                    "Uzman Topçu", "Uzman seviyede topçu. Yüksek isabetlilik ve hasar."),
                
                CrewType.CreateMaster(CrewCodes.GUNNER_MASTER, CrewRole.Gunner,
                    "Usta Topçu", "Usta seviyede topçu. Kritik vuruş konusunda uzman."),
                
                CrewType.CreateLegendary(CrewCodes.GUNNER_LEGENDARY, CrewRole.Gunner,
                    "Efsanevi Topçu", "Efsanevi topçu. Düşmanları tek atışta devirebilir.")
            };
        }

        #endregion

        #region Engineer Crews - Mühendis

        /// <summary>
        /// Mühendis crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateEngineerCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.ENGINEER_NOVICE, CrewRole.Engineer,
                    "Acemi Mühendis", "Yeni başlayan mühendis. Temel tamir becerileri."),
                
                CrewType.CreateExperienced(CrewCodes.ENGINEER_EXPERIENCED, CrewRole.Engineer,
                    "Deneyimli Mühendis", "Tecrübeli mühendis. Hızlı tamir ve güçlendirme."),
                
                CrewType.CreateExpert(CrewCodes.ENGINEER_EXPERT, CrewRole.Engineer,
                    "Uzman Mühendis", "Uzman mühendis. Gemi sistemlerini optimize eder."),
                
                CrewType.CreateMaster(CrewCodes.ENGINEER_MASTER, CrewRole.Engineer,
                    "Usta Mühendis", "Usta mühendis. Geminin tüm mekanik sistemlerine hakim."),
                
                CrewType.CreateLegendary(CrewCodes.ENGINEER_LEGENDARY, CrewRole.Engineer,
                    "Efsanevi Mühendis", "Efsanevi mühendis. Gemiyi maksimum performansa çıkarır.")
            };
        }

        #endregion

        #region Doctor Crews - Doktor

        /// <summary>
        /// Doktor crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateDoctorCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.DOCTOR_NOVICE, CrewRole.Doctor,
                    "Acemi Doktor", "Yeni başlayan doktor. Temel tıbbi bilgiler."),
                
                CrewType.CreateExperienced(CrewCodes.DOCTOR_EXPERIENCED, CrewRole.Doctor,
                    "Deneyimli Doktor", "Tecrübeli doktor. Hızlı tedavi ve şifa."),
                
                CrewType.CreateExpert(CrewCodes.DOCTOR_EXPERT, CrewRole.Doctor,
                    "Uzman Doktor", "Uzman doktor. Gelişmiş şifa teknikleri."),
                
                CrewType.CreateMaster(CrewCodes.DOCTOR_MASTER, CrewRole.Doctor,
                    "Usta Doktor", "Usta doktor. Mürettebatın sağlığını korur."),
                
                CrewType.CreateLegendary(CrewCodes.DOCTOR_LEGENDARY, CrewRole.Doctor,
                    "Efsanevi Doktor", "Efsanevi doktor. Ölümün eşiğinden döndürür.")
            };
        }

        #endregion

        #region Cook Crews - Aşçı

        /// <summary>
        /// Aşçı crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateCookCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.COOK_NOVICE, CrewRole.Cook,
                    "Acemi Aşçı", "Yeni başlayan aşçı. Temel yemek hazırlama becerileri."),
                
                CrewType.CreateExperienced(CrewCodes.COOK_EXPERIENCED, CrewRole.Cook,
                    "Deneyimli Aşçı", "Tecrübeli aşçı. Mürettebatın moralini yükseltir."),
                
                CrewType.CreateExpert(CrewCodes.COOK_EXPERT, CrewRole.Cook,
                    "Uzman Aşçı", "Uzman aşçı. Özel yemeklerle güç artırır."),
                
                CrewType.CreateMaster(CrewCodes.COOK_MASTER, CrewRole.Cook,
                    "Usta Aşçı", "Usta aşçı. Besleyici yemeklerle dayanıklılık sağlar."),
                
                CrewType.CreateLegendary(CrewCodes.COOK_LEGENDARY, CrewRole.Cook,
                    "Efsanevi Aşçı", "Efsanevi aşçı. Büyülü yemeklerle sınırsız güç verir.")
            };
        }

        #endregion

        #region Navigator Crews - Seyir Subayı

        /// <summary>
        /// Seyir Subayı crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateNavigatorCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.NAVIGATOR_NOVICE, CrewRole.Navigator,
                    "Acemi Seyir Subayı", "Yeni başlayan seyir subayı. Temel navigasyon bilgisi."),
                
                CrewType.CreateExperienced(CrewCodes.NAVIGATOR_EXPERIENCED, CrewRole.Navigator,
                    "Deneyimli Seyir Subayı", "Tecrübeli seyir subayı. Güvenli rotalar çizer."),
                
                CrewType.CreateExpert(CrewCodes.NAVIGATOR_EXPERT, CrewRole.Navigator,
                    "Uzman Seyir Subayı", "Uzman seyir subayı. Hızlı ve etkili rotalar."),
                
                CrewType.CreateMaster(CrewCodes.NAVIGATOR_MASTER, CrewRole.Navigator,
                    "Usta Seyir Subayı", "Usta seyir subayı. Fırtınalarda bile yol bulur."),
                
                CrewType.CreateLegendary(CrewCodes.NAVIGATOR_LEGENDARY, CrewRole.Navigator,
                    "Efsanevi Seyir Subayı", "Efsanevi seyir subayı. Denizlerin efendisi.")
            };
        }

        #endregion

        #region Carpenter Crews - Marangoz

        /// <summary>
        /// Marangoz crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateCarpenterCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.CARPENTER_NOVICE, CrewRole.Carpenter,
                    "Acemi Marangoz", "Yeni başlayan marangoz. Temel ahşap işçiliği."),
                
                CrewType.CreateExperienced(CrewCodes.CARPENTER_EXPERIENCED, CrewRole.Carpenter,
                    "Deneyimli Marangoz", "Tecrübeli marangoz. Hızlı gemi tamiri."),
                
                CrewType.CreateExpert(CrewCodes.CARPENTER_EXPERT, CrewRole.Carpenter,
                    "Uzman Marangoz", "Uzman marangoz. Gemi yapısını güçlendirir."),
                
                CrewType.CreateMaster(CrewCodes.CARPENTER_MASTER, CrewRole.Carpenter,
                    "Usta Marangoz", "Usta marangoz. Hasarları anında onarır."),
                
                CrewType.CreateLegendary(CrewCodes.CARPENTER_LEGENDARY, CrewRole.Carpenter,
                    "Efsanevi Marangoz", "Efsanevi marangoz. Gemiyi yeniden doğurur.")
            };
        }

        #endregion

        #region Lookout Crews - Gözetlemeçi

        /// <summary>
        /// Gözetlemeçi crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateLookoutCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.LOOKOUT_NOVICE, CrewRole.Lookout,
                    "Acemi Gözetlemeçi", "Yeni başlayan gözetlemeçi. Temel gözetleme yetenekleri."),
                
                CrewType.CreateExperienced(CrewCodes.LOOKOUT_EXPERIENCED, CrewRole.Lookout,
                    "Deneyimli Gözetlemeçi", "Tecrübeli gözetlemeçi. Düşmanları erken fark eder."),
                
                CrewType.CreateExpert(CrewCodes.LOOKOUT_EXPERT, CrewRole.Lookout,
                    "Uzman Gözetlemeçi", "Uzman gözetlemeçi. Geniş görüş açısı."),
                
                CrewType.CreateMaster(CrewCodes.LOOKOUT_MASTER, CrewRole.Lookout,
                    "Usta Gözetlemeçi", "Usta gözetlemeçi. Hiçbir şey gözünden kaçmaz."),
                
                CrewType.CreateLegendary(CrewCodes.LOOKOUT_LEGENDARY, CrewRole.Lookout,
                    "Efsanevi Gözetlemeçi", "Efsanevi gözetlemeçi. Ufukları aşar.")
            };
        }

        #endregion

        #region Quartermaster Crews - Levazımcı

        /// <summary>
        /// Levazımcı crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateQuartermasterCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.QUARTERMASTER_NOVICE, CrewRole.Quartermaster,
                    "Acemi Levazımcı", "Yeni başlayan levazımcı. Temel malzeme yönetimi."),
                
                CrewType.CreateExperienced(CrewCodes.QUARTERMASTER_EXPERIENCED, CrewRole.Quartermaster,
                    "Deneyimli Levazımcı", "Tecrübeli levazımcı. Etkili kaynak yönetimi."),
                
                CrewType.CreateExpert(CrewCodes.QUARTERMASTER_EXPERT, CrewRole.Quartermaster,
                    "Uzman Levazımcı", "Uzman levazımcı. Optimum kaynak kullanımı."),
                
                CrewType.CreateMaster(CrewCodes.QUARTERMASTER_MASTER, CrewRole.Quartermaster,
                    "Usta Levazımcı", "Usta levazımcı. Hiçbir kaynak israf etmez."),
                
                CrewType.CreateLegendary(CrewCodes.QUARTERMASTER_LEGENDARY, CrewRole.Quartermaster,
                    "Efsanevi Levazımcı", "Efsanevi levazımcı. Sonsuz kaynak sağlar.")
            };
        }

        #endregion

        #region Sailor Crews - Denizci

        /// <summary>
        /// Denizci crew'larını oluşturur (5 tier)
        /// </summary>
        private static List<CrewType> CreateSailorCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateNovice(CrewCodes.SAILOR_NOVICE, CrewRole.Sailor,
                    "Acemi Denizci", "Yeni başlayan denizci. Temel denizcilik becerileri."),
                
                CrewType.CreateExperienced(CrewCodes.SAILOR_EXPERIENCED, CrewRole.Sailor,
                    "Deneyimli Denizci", "Tecrübeli denizci. Hızlı ve çevik çalışma."),
                
                CrewType.CreateExpert(CrewCodes.SAILOR_EXPERT, CrewRole.Sailor,
                    "Uzman Denizci", "Uzman denizci. Tüm gemicilik işlerine hakim."),
                
                CrewType.CreateMaster(CrewCodes.SAILOR_MASTER, CrewRole.Sailor,
                    "Usta Denizci", "Usta denizci. Denizlerin gerçek çocuğu."),
                
                CrewType.CreateLegendary(CrewCodes.SAILOR_LEGENDARY, CrewRole.Sailor,
                    "Efsanevi Denizci", "Efsanevi denizci. Denizlerle bütünleşmiş.")
            };
        }

        #endregion

        #region Captain Crews - Kaptan (Sadece yüksek tier'lar)

        /// <summary>
        /// Kaptan crew'larını oluşturur (3-5 tier)
        /// </summary>
        private static List<CrewType> CreateCaptainCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateExpert(CrewCodes.CAPTAIN_EXPERT, CrewRole.Captain,
                    "Uzman Kaptan", "Uzman kaptan. Deneyimli liderlik yetenekleri."),
                
                CrewType.CreateMaster(CrewCodes.CAPTAIN_MASTER, CrewRole.Captain,
                    "Usta Kaptan", "Usta kaptan. Mürettebatı savaşta yönlendirir."),
                
                CrewType.CreateLegendary(CrewCodes.CAPTAIN_LEGENDARY, CrewRole.Captain,
                    "Efsanevi Kaptan", "Efsanevi kaptan. Denizlerin korkulan adı.")
            };
        }

        #endregion

        #region FirstMate Crews - Birinci Subay

        /// <summary>
        /// Birinci Subay crew'larını oluşturur (2-5 tier)
        /// </summary>
        private static List<CrewType> CreateFirstMateCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateExperienced(CrewCodes.FIRSTMATE_EXPERIENCED, CrewRole.FirstMate,
                    "Deneyimli Birinci Subay", "Deneyimli birinci subay. Kaptanın sağ kolu."),
                
                CrewType.CreateExpert(CrewCodes.FIRSTMATE_EXPERT, CrewRole.FirstMate,
                    "Uzman Birinci Subay", "Uzman birinci subay. Mükemmel koordinasyon."),
                
                CrewType.CreateMaster(CrewCodes.FIRSTMATE_MASTER, CrewRole.FirstMate,
                    "Usta Birinci Subay", "Usta birinci subay. Mürettebatın babası."),
                
                CrewType.CreateLegendary(CrewCodes.FIRSTMATE_LEGENDARY, CrewRole.FirstMate,
                    "Efsanevi Birinci Subay", "Efsanevi birinci subay. Kaptanın gölgesi.")
            };
        }

        #endregion

        #region Surgeon Crews - Cerrah (Özel pozisyon)

        /// <summary>
        /// Cerrah crew'larını oluşturur (3-5 tier)
        /// </summary>
        private static List<CrewType> CreateSurgeonCrews()
        {
            return new List<CrewType>
            {
                CrewType.CreateExpert(CrewCodes.SURGEON_EXPERT, CrewRole.Surgeon,
                    "Uzman Cerrah", "Uzman cerrah. Gelişmiş ameliyat teknikleri."),
                
                CrewType.CreateMaster(CrewCodes.SURGEON_MASTER, CrewRole.Surgeon,
                    "Usta Cerrah", "Usta cerrah. Mucizevi şifa yetenekleri."),
                
                CrewType.CreateLegendary(CrewCodes.SURGEON_LEGENDARY, CrewRole.Surgeon,
                    "Efsanevi Cerrah", "Efsanevi cerrah. Ölümle pazarlık yapar.")
            };
        }

        #endregion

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