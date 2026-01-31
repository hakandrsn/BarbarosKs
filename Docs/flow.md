🏴‍☠️ BarbarosKs Backend & Shared Architecture Master Plan
Vizyon: Unity sadece bir görselleştiricidir. Gerçek (Envanter, Statlar, Ekonomi, Hile Koruması) Backend'de yaşar. Teknoloji: .NET Core, PostgreSQL, Entity Framework Core, CQRS Pattern.

🛠 BÖLÜM 1: TEMEL VE SHARED KERNEL (FAZ 1-5)
Amaç: Unity ve Backend'in ortak konuşacağı dili oluşturmak ve eski kodları temizlemek.

Faz 1: Shared Kernel Temizliği ve Enum Konsolidasyonu
Hedef: BarbarosKs.Shared projesini tek gerçek kaynak yapmak.

Aksiyonlar:

ItemType enumunu güncelle: Cannonball, Material, Equipment, QuestItem, Consumable değerlerini ekle.

Rarity enumunu güncelle: Common, Uncommon, Rare, Epic, Legendary.

ShipType enumunu güncelle: Gonzales, Marta, Aziz, Zoro, Bazengineer.

CrewRole enumunu güncelle: Captain, Gunner, Navigator, vb.

Temizlik: Proje genelinde bu enumların kopyası olan tüm dosyaları sil. Sadece Shared referans verilecek.

Faz 2: DTO Yapılandırması (Data Transfer Objects)
Hedef: Veritabanı varlıklarını (Entities) gizlemek.

Oluşturulacak DTO'lar:

ItemDto: Tüm eşyalar için genel taşıyıcı.

ShipDataDto: Unity'nin Login'de alacağı devasa veri paketi.

InventoryDto: Slot tabanlı envanter görünümü.

CrewSlotDto: Hangi tayfanın nerede çalıştığı.

Faz 3: Global Sabitler (Constants) ve Formüller
Hedef: Hasar formülleri veya XP sınırları hem Client hem Server'da aynı olmalı.

İçerik:

GameConstants.cs: MaxLevel, InventorySize, BaseShipHP gibi değerler.

ExperienceCurve.cs: Seviye atlamak için gereken XP formülü (Shared içinde statik metot).

Faz 4: Auth & Account Entity Refactoring
Hedef: Güvenli giriş ve hesap yönetimi.

Entity Güncellemesi (Account):

IsBanned, BanReason, PremiumCurrency (Pearls) alanlarının kontrolü.

Entity Güncellemesi (Player):

AvatarUrl, Title, Reputation alanları.

Faz 5: Legacy Tabloların İşaretlenmesi (Deprecation)
Aksiyon: Cannonballs tablosu, OldInventory tabloları veritabanında [Obsolete] olarak işaretlenecek veya migration ile _backup adıyla yeniden adlandırılacak (Veri kaybı önlemek için, sonra silinecek).

📦 BÖLÜM 2: EVRENSEL EŞYA SİSTEMİ (ITEMIZATION) (FAZ 6-15)
Amaç: Gülleler dahil her şeyi tek bir Items tablosunda ve mantığında toplamak.

Faz 6: Item Entity Tasarımı (Master Table)
Tablo: Items

Alanlar:

Id (Guid), Code (int - Unity ID'si: 120001 vb.)

Name, Description

Type (Enum: Cannonball, Equipment...)

Rarity (Enum)

MaxStackSize (Gülleler için 10000, ekipman için 1,Generic için 100,QuestItem için 1,Consumable için 4)

BasePrice (Alış fiyatı), SellPrice (%45 azaltılmış hali)

Weight (Ağırlık)

PropertiesJson (JSONB): Kritik alan! Gülle hasarı, efekt adı, ekipman bonusu burada tutulacak (burada sadece gülle için değil, tüm itemler için olabilir özelliktir bu örneğin güvertede bu lsitede olacaktır güverte 1.seviye için 100 hull verebilirken yelken sadece 5 hız verir gibi düşün. bazı itemelrde bu alan hiç olmayabilir burası ÇOK ÖNEMLİ**** hız için sadece Speed key kullan gibi aynı özellikler asla farklı key ile adlandırılmamalı bazı gülleler alec yadda zehir hasarı veren bunlarda sürekli hasar süresi hasar aralığı ve tipi verirsin sana bırakıyorum.).

Faz 7: Gülle Verilerinin Migrasyonu (ben yaptım sen güncellersin içerikler "/data/items.json" içinde.)

Faz 8: Item Factory & Validator
Kod: ItemFactory.cs

İşlev: Veritabanından gelen ham PropertiesJson verisini item type değerine göre deserializ edip item type'a göre nesne oluşturur. her item type için özel olabilir

Faz 9: ShipItem Entity (Unified Inventory)
Tablo: ShipInventory

Alanlar:

Id, ShipId (FK), ItemId (FK)

Quantity (Adet)

SlotIndex (Envanterdeki sırası)

IsEquipped (Bool - Giyili mi?)

EquippedSlot (Enum: None, Deck, Sail, Hull, AmmoSlot)

Faz 10: Envanter Yönetimi (Business Logic)
Metotlar:

AddItem(shipId, itemCode, amount): Stack limitini kontrol et, varsa üstüne ekle, yoksa yeni slot aç.

RemoveItem(shipId, itemCode, amount): Varlığını kontrol et, düşür, 0 ise sil.

Faz 11: Ekipman Kuşanma Mantığı (Equip/Unequip)
Kural: Bir gemide aynı anda sadece 1 Yelken takılabilir.

Logic: Kullanıcı bir item'ı Equip etmek istediğinde;

Item Equipment tipinde mi?

O slotta başka item var mı? Varsa çıkar (Swap).

IsEquipped = true yap.

burada önemli bir konu şu item değiştirmek siteyen kullanıcı buraya (backend) gelmeden server herşeyi biliyor orada ram de değiştirecek anlık hesaplanacak ve yeni datasını alacak buraya gelen güncel yeni data olacak.

Faz 12: Gülle Seçim Mantığı (Ammo Slot)
Özel Durum: Gülleler "Giyilmez", "Aktif Edilir".

Ship Entity: ActiveCannonballItemId (Guid) alanı eklenecek.

Logic: Kullanıcı gülle seçtiğinde bu ID güncellenecek. Unity bu ID'ye bakıp hangi mermiyi atacağını bilecek. (server da yapılacak burası sadece güncellenecek sonraki giriş için)

Faz 13: Item Shop (Market) Altyapısı
Tablo: ShopListings (Hangi item, hangi fiyata, hangi limanda satılıyor).

Logic: BuyItem işlemi -> Kullanıcı parasını düş -> Envantere AddItem yap (Transactional).

Faz 14: Loot & Drop Sistemi Tanımları
Yapı: Hangi NPC hangi Item'ı düşürür?

Tablo: LootTables (NpcId, ItemId, DropChance (iç içe şanslar olmalı kaç tane item düşecek için çalışacak önce sonra düşecek item seviyesi için çalışacak sonra da hangi item olacağı şeklinde çalışacak)).

Faz 15: Item Testleri (Unit Tests)
Test: JSON parse ediliyor mu? Stackleme düzgün çalışıyor mu? Gülleler doğru ItemType ile geliyor mu?

⚓ BÖLÜM 3: GEMİ VE STAT SİSTEMİ (FAZ 16-30)
Amaç: Gemi istatistiklerinin (HP, Hız, Hasar) hesaplandığı motoru kurmak.

Faz 16: Ship Entity Finalizasyonu
Temizlik: Eski Cannonballs listesini sil. Yerine ICollection<ShipItem> Inventory bağla.

Alanlar: Level, XP, Hull, Vigor, ActiveSkinId.

Faz 17: ShipStats Value Object
Yapı: Veritabanında olmayan, sadece hesaplama sonucu oluşan sınıf.

Değerler: FinalAttackPower, FinalSpeed, FinalArmor, FinalReloadTime ve diğer geminin değişebilecek statları.

Faz 18: Stat Hesaplama Motoru (Çekirdek)
Class: ShipStatCalculator

Görevi:

Geminin BaseStats (Level ve Type'a göre) al.

Envanterde IsEquipped=true olan itemları bul.

Itemların PropertiesJson verisindeki bonusları topla (Örn: +10 Hız).

Sonucu ShipStats olarak döndür.

Faz 19: Gülle Hasarı Entegrasyonu
Mantık: Saldırı gücü = (Gemi Saldırı Gücü + Gülle BaseDamage).

İşlem: ShipStatCalculator içine aktif güllenin statlarını ekle.

Faz 20: Gemi Leveling Sistemi
Logic: AddExperience(amount) metodu.

Olay: Level atlayınca MaxHull ve MaxVigor artar. Database'e kaydedilir.

Faz 21: Skin & Kozmetik Sistemi
Tablo: ShipSkins (Unlock edilen skinler).

Item: Skinler de birer Item olabilir (ItemType.Cosmetic).

Faz 22: Gemi Tamir Mantığı
Endpoint: POST /api/ship/repair

Logic: Tamir maliyetini (Gold) hesapla -> Parayı düş -> CurrentHull = MaxHull yap.

Faz 23: Gemi Yaratma (Starter Ship)
Senaryo: Yeni oyuncu kayıt olduğunda.

İşlem: Oyuncuya varsayılan bir gemi (Örn: Sloop) ver. Envanterine 100 adet "Taş Güllesi" (ItemCode: 120001) ekle.

Faz 24: Gemi Ölüm ve Batma Senaryosu
Logic: CurrentHull <= 0 olduğunda IsSinking = true.

Ceza: Belki biraz XP veya Altın kaybı (Config'den ayarlanabilir). (not olarak ekle todo şeklinde yapacağız)

Faz 25: Stat Testleri
Test: Gemiye +50 Hasar veren bir yelken takıldığında GetCalculatedStats() sonucu doğru artıyor mu?

👥 BÖLÜM 4: MÜRETTEBAT (CREW) SİSTEMİ (FAZ 26-35)
Amaç: Tayfaları işe alma, atama ve bonuslarını işleme.

Faz 26: CrewType Tanımları (Items gibi Statik)
Tablo: CrewDefinitions (Item tablosuna benzer ama tayfalar için).

Alanlar: Code, Name, Role (Gunner, Cook), Tier, Salary, BonusesJson.

Örnek: "Efsanevi Topçu" -> Bonus: { "ReloadSpeed": -0.5, "CritChance": 5 }

Faz 27: ShipCrew Entity (Gemideki Tayfa)
Tablo: ShipCrew

Alanlar:

Id, ShipId

CrewDefinitionId (FK)

IsAssigned (Görevde mi?)

Mood (Moral seviyesi - Opsiyonel)

Faz 28: Tayfa İşe Alma (Hiring)
Endpoint: POST /api/crew/hire

Logic: Limandaki tavernadan tayfa seç -> Parasını öde -> ShipCrew tablosuna ekle.

Faz 29: Tayfa Atama (Assign)
Kısıt: Bir geminin MaxCrewCapacity değeri vardır (Örn: 5 kişi).

Logic: Tayfayı aktif et. Eğer kapasite dolduysa hata dön.

Faz 30: Tayfa Bonuslarının Stat Motoruna Eklenmesi
Update: Faz 18'deki ShipStatCalculator güncellenecek.

İşlem: Aktif tayfaların BonusesJson değerlerini gemi statlarına ekle.

Faz 31: Tayfa Maaş Sistemi (Ekonomi)
Job: Günlük/Haftalık çalışan bir Background Job.

İşlem: Her oyuncunun tayfa maaşlarını kasadan düş. Parası yoksa tayfalar pasife düşer (İsyan!).

Faz 32: Tayfa Kovma (Fire)
Endpoint: POST /api/crew/fire

Logic: ShipCrew kaydını sil.

Faz 33-35: Tayfa UI DTO'ları ve Testleri
💰 BÖLÜM 5: EKONOMİ VE TİCARET (FAZ 36-45)
Amaç: Para akışını yönetmek.

Faz 36: Para Birimleri Yönetimi
Entity: Player içinde Gold, Silver, Pearls (Premium), Artifacts.

Güvenlik: Tüm para işlemleri Transaction bloğu içinde yapılmalı.

Faz 37: TransactionHistory Tablosu
Amaç: Loglama. Kim ne zaman ne aldı?

Alanlar: PlayerId, Amount, CurrencyType, Reason (Örn: "Bought Cannonball x100").

Faz 38: Dinamik Fiyatlandırma (Opsiyonel İleri Seviye)
Fikir: Bazı itemların fiyatı talebe göre değişebilir.

Faz 39: Ganimet Satışı (Sell Items)
Endpoint: POST /api/shop/sell

Logic: Item'ı envanterden sil -> SellPrice * Adet kadar altını oyuncuya ekle.

⚔️ BÖLÜM 6: API VE ENTEGRASYON (FAZ 46-50)
Amaç: Unity'nin konuşacağı nihai endpointleri açmak.

Faz 46: CombatController (Başlangıç Verisi)
Endpoint: GET /api/combat/init/{shipId}

Dönüş: ShipDataDto (Tüm hesaplanmış statlar, aktif gülle ID'si, aktif skiller). Unity bunu alıp savaşı başlatır.

Faz 47: InventoryController
Endpointler: GetInventory, EquipItem, UnequipItem, SetActiveCannonball.

Faz 48: PortController
Endpointler: Dock, Undock, Repair, RefillAmmo.

Faz 49: Performans Cache (Redis)
Amaç: GetCalculatedStats her savaşta veritabanını yormasın.

Logic: Hesaplanan statları Redis'e ship:stats:{id} olarak 5 dakikalığına kaydet.

Faz 50: Nihai Temizlik ve Dokümantasyon
İşlem: Kullanılmayan tüm Old... tablolarını sil. Swagger dokümanlarını güncelle.

📝 Örnek Veritabanı Modeli (Code-First Özeti)
Sadece Item ve Properties yapısının nasıl olacağına dair kritik bir örnek:

C#

// Domain/Entities/Item.cs
public class Item : BaseEntity
{
    public int Code { get; set; } // 120001
    public string Name { get; set; } // Taş Güllesi
    public ItemType Type { get; set; } // Cannonball
    public int MaxStackSize { get; set; } // 1000
    
    // JSONB column in Postgres
    [Column(TypeName = "jsonb")]
    public string PropertiesJson { get; set; } 
    
    // Helper method to get Typed Properties
    public T GetProperties<T>() where T : ItemPropertiesBase
    {
        return JsonSerializer.Deserialize<T>(PropertiesJson);
    }
}

// Shared/DTOs/ItemProperties.cs
public class CannonballProperties : ItemPropertiesBase
{
    public int BaseDamage { get; set; } // 40
    public string ImpactEffect { get; set; } // "stone_impact"
    public int RangeBonus { get; set; }
    public int? PoisonDamage { get; set; } // Nullable, her güllede yok
}