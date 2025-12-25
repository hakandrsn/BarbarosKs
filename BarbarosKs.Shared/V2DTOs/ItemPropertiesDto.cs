namespace BarbarosKs.Shared.V2DTOs
{
public class ItemPropertiesDto
    {
        // --- 1. SAVAŞ STATLARI (Gülleler & Silahlar) ---
        public int? BaseDamage { get; set; }        // Gülle hasarı
        public float? RangeBonus { get; set; }      // Menzil artışı
        public float? AccuracyBonus { get; set; }   // İsabet artışı
        public float? CriticalChanceBonus { get; set; } // Kritik şans
        public int? ArmorPiercing { get; set; }     // Zırh delme
        public int? StructureDamage { get; set; }   // Yapı hasarı (Kale/Gemi)
        public int? SailDamage { get; set; }        // Yelken hasarı (Zincir gülle)
        public int? CrewDamage { get; set; }        // Mürettebat hasarı

        // --- 2. GÖRSEL EFEKTLER (VFX - Gülle & Büyü) ---
        public string ImpactEffect { get; set; }    // Çarpma efekti ("stone_impact")
        public string TrailEffect { get; set; }     // Gidiş izi ("fire_trail")
        public string MuzzleEffect { get; set; }    // Namlu çıkış efekti
        public string AuraEffect { get; set; }      // Mermi etrafındaki aura

        // --- 3. DURUM ETKİLERİ (Debuffs - Zehir, Buz, Ateş) ---
        public int? PoisonDamage { get; set; }
        public float? PoisonDuration { get; set; }
        public int? BurnDamage { get; set; }
        public float? BurnDuration { get; set; }
        public int? SlowAmount { get; set; }        // Yavaşlatma miktarı
        public float? SlowDuration { get; set; }
        public int? ChainTargets { get; set; }      // Sekme sayısı (Şok gülle)
        public int? ManaDrain { get; set; }         // Mana emme

        // --- 4. KOZMETİK & SKIN (Skinler için) ---
        public int? TargetItemCode { get; set; }    // Bu skin hangi eşya için? (Örn: 120001)
        public int? SkinIndex { get; set; }         // Unity listesindeki sırası

        // --- 5. GEMİ EKİPMAN STATLARI (Yelken, Gövde) ---
        public float? SpeedBonus { get; set; }      // Hız (Yelken)
        public float? TurnRateBonus { get; set; }   // Dönüş hızı (Dümen)
        public int? HullBonus { get; set; }         // Ekstra can (Gövde kaplama)
        public int? CargoBonus { get; set; }        // Kargo kapasitesi (Ambar)

        // --- 6. TÜKETİLEBİLİR (Potlar, Kitler) ---
        public int? HealAmount { get; set; }        // İyileştirme
        public int? RepairAmount { get; set; }      // Tamir miktarı
        
        // --- 7. EKİPMAN META VERİLERİ (Entity'den taşınanlar) ---
        public int? EquipmentSlot { get; set; }     // Hangi slota takılır? (Enum int değeri)
        public int? MaxDurability { get; set; }     // Maksimum dayanıklılık (0 ise kırılmaz)
        
        // --- 8. KULLANIM & KISITLAMALAR ---
        public float? Cooldown { get; set; }        // Kullanım bekleme süresi (Saniye)
        public int? UsageLimit { get; set; }        // Kaç kere kullanılabilir? (Charges)
        
        // --- 5. BÖLÜME EK (Mevcut Gemi Statları altına ekle) ---
        public float? AttackSpeedBonus { get; set; } // Saldırı hızı / Top dolum süresi bonusu
        public float? ExplorationRange { get; set; } // Keşif menzili
    }
}