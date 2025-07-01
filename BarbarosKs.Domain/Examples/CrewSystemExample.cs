using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.Enums;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Examples;

/// <summary>
/// Tayfa sistemi kullanım örnekleri
/// Bu sınıf, yeni tayfa sisteminin nasıl kullanılacağını gösterir
/// </summary>
public static class CrewSystemExample
{
    /// <summary>
    /// Temel tayfa sistemi örneği
    /// </summary>
    public static void BasicCrewSystemExample()
    {
        // 1. Gemi oluştur
        var playerId = Guid.NewGuid();
        var ship = new Ship("Barbaros", ShipType.Gonzales, playerId);
        
        Console.WriteLine("=== GEMİ TEMEL STATLARI ===");
        Console.WriteLine($"Saldırı Gücü: {ship.AttackPower:F2}");
        Console.WriteLine($"Zırh: {ship.Armor:F2}");
        Console.WriteLine($"Hız: {ship.Speed:F2}");
        Console.WriteLine($"Top Gücü: {ship.CannonPower:F2}");
        Console.WriteLine($"İsabet Oranı: {ship.HitRate:F2}%");
        Console.WriteLine($"Şifa Gücü: {ship.HealingPower:F2}");
        Console.WriteLine();

        // 2. Tayfa üyeleri oluştur
        var captain = new ShipCrew("Kaptan Ahmet", CrewRole.Captain, ship.Id);
        var gunner = new ShipCrew("Topçu Mehmet", CrewRole.Gunner, ship.Id);
        var doctor = new ShipCrew("Doktor Ali", CrewRole.Doctor, ship.Id);
        var navigator = new ShipCrew("Seyirci Veli", CrewRole.Navigator, ship.Id);

        // 3. Tayfa üyelerini gemiye ekle
        ship.AddCrewMember(captain);
        ship.AddCrewMember(gunner);
        ship.AddCrewMember(doctor);
        ship.AddCrewMember(navigator);

        Console.WriteLine("=== TAYFA ÜYELERİ ===");
        foreach (var crew in ship.GetActiveCrew())
        {
            Console.WriteLine($"{crew.Name} - {crew.GetRoleDisplayName()}");
            Console.WriteLine($"  Seviye: {crew.Level}, Etkinlik: %{crew.CalculateEfficiency() * 100:F1}");
            Console.WriteLine($"  Sadakat: {crew.Loyalty}%, Moral: {crew.Morale}%, Yorgunluk: {crew.Fatigue}%");
            
            var properties = crew.GetProperties();
            if (properties != null)
            {
                Console.WriteLine($"  Bonuslar: {properties.GetDescription().Replace("\n", " | ")}");
            }
            Console.WriteLine();
        }

        // 4. Toplam bonusları hesapla
        var totalBonuses = ship.CalculateCrewBonuses();
        Console.WriteLine("=== TOPLAM TAYFA BONUSLARI ===");
        Console.WriteLine(totalBonuses.GetDescription());
        Console.WriteLine();

        // 5. Geminin toplam statlarını göster
        Console.WriteLine("=== GEMİ TOPLAM STATLARI (Tayfa Bonusları Dahil) ===");
        Console.WriteLine($"Saldırı Gücü: {ship.GetTotalAttackPower():F2} (+{totalBonuses.AttackPower:F2})");
        Console.WriteLine($"Zırh: {ship.GetTotalArmor():F2} (+{totalBonuses.Armor:F2})");
        Console.WriteLine($"Hız: {ship.GetTotalSpeed():F2} (+{totalBonuses.Speed:F2})");
        Console.WriteLine($"Top Gücü: {ship.GetTotalCannonPower():F2} (+{totalBonuses.CannonPower:F2})");
        Console.WriteLine($"İsabet Oranı: {ship.GetTotalHitRate():F2}% (+{totalBonuses.HitRate:F2}%)");
        Console.WriteLine($"Şifa Gücü: {ship.GetTotalHealingPower():F2} (+{totalBonuses.HealingPower:F2})");
        Console.WriteLine($"Maksimum Can: {ship.GetTotalMaxHull()} (+{totalBonuses.MaxHull})");
        Console.WriteLine($"Maksimum Mana: {ship.GetTotalMaxVigor()} (+{totalBonuses.MaxVigor})");
        Console.WriteLine();
    }

    /// <summary>
    /// Tayfa seviye atlama örneği
    /// </summary>
    public static void CrewLevelUpExample()
    {
        var playerId = Guid.NewGuid();
        var ship = new Ship("Test Gemisi", ShipType.Marta, playerId);
        
        // Seviye 1 topçu oluştur
        var gunner = new ShipCrew("Deneyimli Topçu", CrewRole.Gunner, ship.Id);
        ship.AddCrewMember(gunner);

        Console.WriteLine("=== TAYFA SEVİYE ATLAMA ÖRNEĞİ ===");
        Console.WriteLine($"Başlangıç - {gunner.Name}:");
        Console.WriteLine($"  Seviye: {gunner.Level}, Deneyim: {gunner.Experience}");
        
        var initialProperties = gunner.GetProperties();
        if (initialProperties != null)
        {
            Console.WriteLine($"  Top Gücü Bonusu: +{initialProperties.CannonPower:F2}");
            Console.WriteLine($"  İsabet Bonusu: +{initialProperties.HitRate:F2}%");
        }
        Console.WriteLine();

        // Deneyim ekle ve seviye atlat
        for (int i = 1; i <= 4; i++)
        {
            var expToAdd = i switch
            {
                1 => 100, // Seviye 2'ye çık
                2 => 150, // Seviye 3'e çık
                3 => 250, // Seviye 4'e çık
                4 => 500, // Seviye 5'e çık
                _ => 0
            };

            var leveledUp = gunner.AddExperience(expToAdd);
            if (leveledUp)
            {
                Console.WriteLine($"Seviye {gunner.Level}'e çıktı!");
                Console.WriteLine($"  Toplam Deneyim: {gunner.Experience}");
                Console.WriteLine($"  Maaş: {gunner.Salary} altın");
                
                var newProperties = gunner.GetProperties();
                if (newProperties != null)
                {
                    Console.WriteLine($"  Yeni Top Gücü Bonusu: +{newProperties.CannonPower:F2}");
                    Console.WriteLine($"  Yeni İsabet Bonusu: +{newProperties.HitRate:F2}%");
                }
                Console.WriteLine();
            }
        }

        // Final durumu
        Console.WriteLine($"Final Durum - {gunner.Name}:");
        Console.WriteLine($"  Seviye: {gunner.Level}/5");
        Console.WriteLine($"  Etkinlik: %{gunner.CalculateEfficiency() * 100:F1}");
        Console.WriteLine($"  Maaş: {gunner.Salary} altın");
        
        var finalProperties = gunner.GetProperties();
        if (finalProperties != null)
        {
            Console.WriteLine($"  Final Bonuslar:");
            Console.WriteLine($"    {finalProperties.GetDescription().Replace("\n", "\n    ")}");
        }
        Console.WriteLine();
    }

    /// <summary>
    /// Tayfa durumu yönetimi örneği
    /// </summary>
    public static void CrewStatusManagementExample()
    {
        var playerId = Guid.NewGuid();
        var ship = new Ship("Durum Testi", ShipType.Gonzales, playerId);
        
        var sailor = new ShipCrew("Test Denizcisi", CrewRole.Sailor, ship.Id);
        ship.AddCrewMember(sailor);

        Console.WriteLine("=== TAYFA DURUM YÖNETİMİ ÖRNEĞİ ===");
        Console.WriteLine($"Başlangıç Durumu:");
        Console.WriteLine($"  Sadakat: {sailor.Loyalty}%, Moral: {sailor.Morale}%, Yorgunluk: {sailor.Fatigue}%");
        Console.WriteLine($"  Çalışabilir mi: {sailor.CanWork()}");
        Console.WriteLine($"  Etkinlik: %{sailor.CalculateEfficiency() * 100:F1}");
        Console.WriteLine();

        // Sadakat düşür
        sailor.ChangeLoyalty(-30);
        Console.WriteLine("Sadakat düşürüldü (-30):");
        Console.WriteLine($"  Sadakat: {sailor.Loyalty}%, Etkinlik: %{sailor.CalculateEfficiency() * 100:F1}");
        Console.WriteLine();

        // Yorgunluk artır
        sailor.ChangeFatigue(50);
        Console.WriteLine("Yorgunluk arttırıldı (+50):");
        Console.WriteLine($"  Yorgunluk: {sailor.Fatigue}%, Etkinlik: %{sailor.CalculateEfficiency() * 100:F1}");
        Console.WriteLine();

        // Yaralama
        sailor.SetInjured(true);
        Console.WriteLine("Tayfa yaralandı:");
        Console.WriteLine($"  Yaralı: {sailor.IsInjured}, Çalışabilir: {sailor.CanWork()}");
        Console.WriteLine($"  Moral: {sailor.Morale}%, Yorgunluk: {sailor.Fatigue}%");
        Console.WriteLine();

        // İyileştirme
        sailor.SetInjured(false);
        sailor.Rest(); // Dinlenme
        sailor.ChangeLoyalty(40); // Sadakat artır
        Console.WriteLine("İyileştirme ve dinlenme sonrası:");
        Console.WriteLine($"  Sadakat: {sailor.Loyalty}%, Moral: {sailor.Morale}%, Yorgunluk: {sailor.Fatigue}%");
        Console.WriteLine($"  Çalışabilir: {sailor.CanWork()}, Etkinlik: %{sailor.CalculateEfficiency() * 100:F1}");
        Console.WriteLine();
    }

    /// <summary>
    /// Farklı roller ve bonusları karşılaştırma örneği
    /// </summary>
    public static void CrewRoleComparisonExample()
    {
        var playerId = Guid.NewGuid();
        var ship = new Ship("Karşılaştırma Gemisi", ShipType.Gonzales, playerId);

        Console.WriteLine("=== TAYFA ROLLERİ KARŞILAŞTIRMASI ===");
        
        var roles = Enum.GetValues<CrewRole>();
        foreach (var role in roles)
        {
            var crewMember = new ShipCrew($"Test {role}", role, ship.Id);
            ship.AddCrewMember(crewMember);
            
            var properties = crewMember.GetProperties();
            Console.WriteLine($"{crewMember.GetRoleDisplayName()} (Seviye {crewMember.Level}):");
            Console.WriteLine($"  Maaş: {crewMember.Salary} altın");
            
            if (properties != null)
            {
                var description = properties.GetDescription();
                if (description != "Bonus yok")
                {
                    Console.WriteLine($"  Bonuslar: {description.Replace("\n", " | ")}");
                }
                else
                {
                    Console.WriteLine($"  Bonuslar: Yok");
                }
            }
            Console.WriteLine();
        }

        // Toplam gemi bonusları
        var totalBonuses = ship.CalculateCrewBonuses();
        Console.WriteLine("=== TOPLAM GEMİ BONUSLARI ===");
        Console.WriteLine($"Aktif Tayfa: {ship.GetWorkingCrewCount()}/{ship.GetTotalCrewCount()}");
        Console.WriteLine($"Ortalama Etkinlik: %{ship.GetAverageCrewEfficiency() * 100:F1}");
        Console.WriteLine("Toplam Bonuslar:");
        Console.WriteLine(totalBonuses.GetDescription().Replace("\n", "\n  "));
        Console.WriteLine();
    }

    /// <summary>
    /// Tüm örnekleri çalıştır
    /// </summary>
    public static void RunAllExamples()
    {
        Console.WriteLine("BARBAROS KS - TAYFA SİSTEMİ ÖRNEKLERİ");
        Console.WriteLine("=====================================");
        Console.WriteLine();

        BasicCrewSystemExample();
        Console.WriteLine("=====================================");
        Console.WriteLine();

        CrewLevelUpExample();
        Console.WriteLine("=====================================");
        Console.WriteLine();

        CrewStatusManagementExample();
        Console.WriteLine("=====================================");
        Console.WriteLine();

        CrewRoleComparisonExample();
        Console.WriteLine("=====================================");
        Console.WriteLine();

        Console.WriteLine("Tüm örnekler tamamlandı!");
    }
}
