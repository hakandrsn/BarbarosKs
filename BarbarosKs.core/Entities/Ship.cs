using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using BarbarosKs.core.Enums;

namespace BarbarosKs.core.Entities;

public class Ship
{
    private Ship()
    {
    } // EF Core için boş constructor

    public Ship(string name, Guid playerId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentNullException(nameof(name), "Gemi adı boş olamaz.");

        if (name.Length > 100)
            throw new ArgumentException("Gemi adı 100 karakterden uzun olamaz.", nameof(name));

        Name = name;
        PlayerId = playerId;
        // Varsayılan değerleri ayarla
        // InitializeDefaultStats(name, playerId);
    }

    [Key] public Guid Id { get; private set; } = Guid.NewGuid();

    [Required] [MaxLength(100)] public string Name { get; private set; }

    [Required] public int BaseHullDurability { get; private set; } = 1000;

    public bool IsActive { get; private set; } = false; // Oyuncunun aktif olarak kullandığı gemi mi?
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; } = 0;
    public int RequiredExperienceForNextLevel => (int)(Level * 1000 * 1.25); // Seviye başına 500 XP gereksinimi

    // Gemi konumu ve rotası
    public string CurrentPosition { get; private set; } // Harita üzerindeki koordinat veya bölge adı
    public string? Destination { get; private set; } // Hedef konum (varsa)
    public DateTime? EstimatedArrival { get; private set; } // Tahmini varış zamanı
    public bool IsInCombat { get; private set; } = false; // Savaşta mı?
    public bool IsDocked { get; private set; } = true; // Limanda mı?

    // Mürettebat
    public int CrewCapacity { get; private set; } = 15; // Maksimum mürettebat sayısı
    public int CurrentCrewCount { get; private set; } = 2; // Mevcut mürettebat sayısı
    public int CrewMorale { get; private set; } = 100; // Mürettebat morali (0-100)

    // Para Birimleri (Gemiye ait olanlar)
    public int Gold { get; private set; } = 1000;

    // Kargo kapasitesi
    public int MaxCargoCapacity { get; private set; } = 50;
    public int CurrentCargoLoad => Inventory.Sum(i => i.Quantity * i.Item.Weight);
    public bool HasAvailableCargoSpace => CurrentCargoLoad < MaxCargoCapacity;

    // Geminin temel istatistikleri
    // Bu sadece veritabanı kaydı, hesaplamalar servis katmanında yapılacak
    public int CurrentHullDurability { get; set; }

    // Yakıt/Erzak sistemi
    public int MaxSupplies { get; private set; } = 1000;
    public int CurrentSupplies { get; private set; } = 1000;
    public float SupplyConsumptionRate { get; private set; } = 1; // Birim zamanda tüketilen erzak

    // Gemi durumu
    public float RepairProgress { get; private set; } = 0; // Tamir ilerleme yüzdesi
    public bool IsRepairing { get; private set; } = false;
    public bool IsSinking => CurrentHullDurability <= 0;

    // Savaş istatistikleri
    public int TotalVictories { get; private set; } = 0;
    public int TotalDefeats { get; private set; } = 0;
    public int TotalDamageDealt { get; private set; } = 0;
    public int TotalDamageReceived { get; private set; } = 0;
    public int ShipsDestroyed { get; private set; } = 0;
    
    public int BossesDestroyed { get; private set; } = 0;
    public int NpcDestroyed { get; private set; } = 0;

    // Özelleştirme
    [MaxLength(255)] public string? FlagImageUrl { get; private set; } // Bayrak resmi
    [MaxLength(255)] public string? HullPaintColor { get; private set; } // Gövde boya rengi

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    // İlişkiler
    [Required] public Guid PlayerId { get; private set; } // Foreign Key

    [ForeignKey(nameof(PlayerId))] public Player Player { get; private set; }

    public ICollection<EquipmentSlot> Equipment { get; private set; } = new List<EquipmentSlot>();
    public ICollection<InventoryItem> Inventory { get; private set; } = new List<InventoryItem>();
    public ICollection<ShipLog> Logs { get; private set; } = new List<ShipLog>();
    public ICollection<ShipCrew> Crew { get; private set; } = new List<ShipCrew>();

    // Gemi özellikleri metodları
    public void Rename(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentNullException(nameof(newName), "Gemi adı boş olamaz.");

        if (newName.Length > 100)
            throw new ArgumentException("Gemi adı 100 karakterden uzun olamaz.", nameof(newName));

        Name = newName;
        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"Gemi '{newName}' olarak yeniden adlandırıldı.");
    }

    // Varsayılan değerleri ayarla
    private void InitializeDefaultStats(string name, Guid playerId)
    {
        Name = name;
        PlayerId = playerId;
        CurrentHullDurability = 200; // Başlangıç can değeri
        CrewCapacity = 5; // Başlangıç mürettebat kapasitesi
        //TO DO
        CurrentPosition = "Başlangıç Limanı"; // Başlangıç konumu 
        IsActive = false;
        // Varsayılan başlangıç değerleri
        CrewCapacity = 10;
        MaxCargoCapacity = 100;
        CurrentHullDurability = 200; // Varsayılan başlangıç değeri
        CurrentCrewCount = CrewCapacity / 2; // Başlangıçta yarı mürettebat
        Gold = 100;
        Experience = 0;
        Level = 1;
        BaseHullDurability = 200;
        CurrentSupplies = 50;
        SupplyConsumptionRate = 1;
        IsRepairing = false;
        RepairProgress = 0;
        IsDocked = true;
        IsInCombat = false;
    }

    // Gemi savaş ve denizcilik metodları
    public void SetSail(string destination, DateTime estimatedArrival)
    {
        if (string.IsNullOrWhiteSpace(destination))
            throw new ArgumentNullException(nameof(destination), "Hedef konum boş olamaz.");

        if (estimatedArrival <= DateTime.UtcNow)
            throw new ArgumentException("Tahmini varış zamanı gelecekte olmalıdır.", nameof(estimatedArrival));

        if (IsInCombat)
            throw new InvalidOperationException("Savaş esnasında yelken açılamaz.");

        if (CurrentSupplies <= 0)
            throw new InvalidOperationException("Yeterli erzak olmadan yelken açılamaz.");

        if (IsSinking)
            throw new InvalidOperationException("Batan gemi yelken açamaz.");

        Destination = destination;
        EstimatedArrival = estimatedArrival;
        IsDocked = false;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"'{destination}' istikametinde yelken açıldı. Tahmini varış: {estimatedArrival:g}");
    }

    public void ArriveAtDestination()
    {
        if (string.IsNullOrEmpty(Destination) || !EstimatedArrival.HasValue)
            throw new InvalidOperationException("Gemi şu anda seyahat etmiyor.");

        CurrentPosition = Destination;
        Destination = null;
        EstimatedArrival = null;
        IsDocked = true;

        // Seyahat sonrası erzak tüketimi ve mürettebat moralini güncelle
        ConsumeSupplies(50); // Örnek tüketim
        UpdateCrewMorale(-5); // Seyahat yorgunluğu

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"Gemi '{CurrentPosition}' konumuna ulaştı.");
    }

    public void Dock(string port)
    {
        if (string.IsNullOrWhiteSpace(port))
            throw new ArgumentNullException(nameof(port), "Liman adı boş olamaz.");

        if (IsInCombat)
            throw new InvalidOperationException("Savaş esnasında limana yanaşılamaz.");

        CurrentPosition = port;
        Destination = null;
        EstimatedArrival = null;
        IsDocked = true;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"Gemi '{port}' limanına yanaştı.");
    }

    public void EnterCombat()
    {
        if (IsInCombat)
            return;

        if (IsSinking)
            throw new InvalidOperationException("Batan gemi savaşa giremez.");

        IsInCombat = true;
        IsDocked = false;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry("Gemi savaşa girdi.");
    }

    public void ExitCombat()
    {
        if (!IsInCombat)
            return;

        IsInCombat = false;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry("Gemi savaştan çıktı.");
    }

    public void TakeDamage(int amount, string source)
    {
        if (amount <= 0)
            throw new ArgumentException("Hasar miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        // NOT: Kompleks hasar hesaplamaları servis katmanında yapılacak
        // Burada sadece temel değişiklikler yapılıyor

        CurrentHullDurability -= amount;
        TotalDamageReceived += (int)amount;

        if (CurrentHullDurability <= 0)
        {
            CurrentHullDurability = 0;
            AddLogEntry($"Gemi '{source}' tarafından batırıldı!");
        }
        else
        {
            AddLogEntry(
                $"Gemi '{source}' tarafından {amount:F1} hasar aldı. Kalan dayanıklılık: {CurrentHullDurability:F1}");
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void DealDamage(float amount)
    {
        // NOT: Karmaşık hasar hesaplamaları servis katmanında yapılacak
        TotalDamageDealt += (int)amount;
        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"Gemi {amount:F1} hasar verdi.");
    }

    public void UseAbility(string abilityName)
    {
        if (string.IsNullOrWhiteSpace(abilityName))
            throw new ArgumentNullException(nameof(abilityName), "Yetenek adı boş olamaz.");

        if (IsSinking)
            throw new InvalidOperationException("Batan gemi yetenek kullanamaz.");

        // NOT: Yetenek etkisi hesaplamaları servis katmanında yapılacak
        AddLogEntry($"\"{abilityName}\" yeteneği kullanıldı.");
        UpdatedAt = DateTime.UtcNow;
    }

    public void Repair(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Tamir miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        if (CurrentHullDurability >= BaseHullDurability)
        {
            CurrentHullDurability = BaseHullDurability;
            IsRepairing = false;
            AddLogEntry("Gemi tamamen tamir edildi.");
            return;
        }

        CurrentHullDurability = Math.Min(CurrentHullDurability + amount, BaseHullDurability);
        IsRepairing = CurrentHullDurability < BaseHullDurability;

        // Tamir ilerleme yüzdesini güncelle
        RepairProgress = (CurrentHullDurability / BaseHullDurability) * 100;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry(
            $"Gemi {amount:F1} birim tamir edildi. Dayanıklılık: {CurrentHullDurability:F1}/{BaseHullDurability:F1}");
    }

    public void StartRepairing()
    {
        if (IsRepairing)
            return;

        if (CurrentHullDurability >= BaseHullDurability)
        {
            AddLogEntry("Gemi zaten tam dayanıklılığa sahip.");
            return;
        }

        if (IsInCombat)
            throw new InvalidOperationException("Savaş esnasında tamir başlatılamaz.");

        IsRepairing = true;
        RepairProgress = (CurrentHullDurability / BaseHullDurability) * 100;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry("Gemi tamiri başlatıldı.");
    }

    public void StopRepairing()
    {
        if (!IsRepairing)
            return;

        IsRepairing = false;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry("Gemi tamiri durduruldu.");
    }

    // Deneyim ve seviye metodları
    public void AddExperience(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Deneyim miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        Experience += amount;

        // Seviye atlama kontrolü
        while (Experience >= RequiredExperienceForNextLevel)
        {
            LevelUp();
        }

        UpdatedAt = DateTime.UtcNow;
    }

    private void LevelUp()
    {
        Level++;

        // Gemi istatistiklerini seviyeye göre artır
        UpdateShipStatsByType();

        // Yeni seviyede tam can ile başla
        CurrentHullDurability = BaseHullDurability;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"Gemi seviye atlayarak {Level}. seviyeye ulaştı!");
    }

    private void UpdateShipStatsByType()
    {
        // Geminin seviye artışına göre temel istatistiklerini güncelle
        BaseHullDurability = 200 + (Level * 30); // Her seviye için +30 can puanı

        // Seviyeye göre mürettebat kapasitesini artır (her 3 seviyede 1)
        CrewCapacity = 10 + ((Level - 1) / 3);

        // Seviyeye göre kargo kapasitesini artır
        MaxCargoCapacity = 100 + (Level * 5); // Her seviye için +5 kargo kapasitesi

        // Seviyeye göre maksimum erzak kapasitesini artır
        MaxSupplies = 1000 + (Level * 50); // Her seviye için +50 erzak kapasitesi

        // Ekipmanlardan gelen bonusları uygula
        ApplyEquipmentBonuses();

        // Log kaydı
        AddLogEntry($"Gemi seviye atlayarak istatistikleri güncellendi. Yeni seviye: {Level}");
    }

    public void RecordVictory(int damageDealt, int goldEarned)
    {
        TotalVictories++;
        TotalDamageDealt += damageDealt;
        AddGold(goldEarned);

        // Zafer deneyimi ve moral artışı
        AddExperience(100 * Level); // Seviye bazlı deneyim
        UpdateCrewMorale(10); // Moral artışı

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"Zafer kazanıldı! {goldEarned} altın ganimet elde edildi.");
    }

    public void RecordDefeat(int damageDealt)
    {
        TotalDefeats++;
        TotalDamageDealt += damageDealt;

        // Yenilgi moral düşüşü
        UpdateCrewMorale(-15); // Moral düşüşü

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry("Savaş kaybedildi.");
    }

    public void RecordShipDestroyed(int exp)
    {
        ShipsDestroyed++;
        AddExperience(exp); // Gemi batırma deneyimi
        UpdateCrewMorale(5); // Ekstra moral artışı

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry("Düşman gemisi batırıldı!");
    }

    // Mürettebat yönetimi metodları
    public void HireCrew(int count)
    {
        if (count <= 0)
            throw new ArgumentException("Mürettebat sayısı sıfırdan büyük olmalıdır.", nameof(count));

        if (CurrentCrewCount + count > CrewCapacity)
            throw new InvalidOperationException($"Bu geminin maksimum mürettebat kapasitesi {CrewCapacity} kişidir.");

        CurrentCrewCount += count;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{count} yeni mürettebat işe alındı. Toplam: {CurrentCrewCount}/{CrewCapacity}");
    }

    public void LoseCrew(int count, string reason)
    {
        if (count <= 0)
            throw new ArgumentException("Mürettebat sayısı sıfırdan büyük olmalıdır.", nameof(count));

        if (count >= CurrentCrewCount)
        {
            CurrentCrewCount = 1; // Kaptan (oyuncu) her zaman kalır
            UpdateCrewMorale(-25); // Büyük moral kaybı
        }
        else
        {
            CurrentCrewCount -= count;
            UpdateCrewMorale(-5); // Küçük moral kaybı
        }

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{reason} nedeniyle {count} mürettebat kaybedildi. Kalan: {CurrentCrewCount}/{CrewCapacity}");
    }

    public void UpdateCrewMorale(int change)
    {
        CrewMorale = Math.Clamp(CrewMorale + change, 0, 100);

        UpdatedAt = DateTime.UtcNow;

        if (change > 0)
            AddLogEntry($"Mürettebat morali {change} puan arttı. Yeni moral: {CrewMorale}/100");
        else if (change < 0)
            AddLogEntry($"Mürettebat morali {Math.Abs(change)} puan düştü. Yeni moral: {CrewMorale}/100");
    }

    // Erzak yönetimi metodları
    public void AddSupplies(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Erzak miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        CurrentSupplies = Math.Min(CurrentSupplies + amount, MaxSupplies);

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{amount} birim erzak eklendi. Toplam: {CurrentSupplies}/{MaxSupplies}");
    }

    public void ConsumeSupplies(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Erzak miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        // Erzak tüketim miktarını mürettebat sayısına göre ayarla
        int actualConsumption = (int)(amount * (CurrentCrewCount / 10.0f));
        actualConsumption = Math.Max(1, actualConsumption); // En az 1 birim tüketilir

        if (CurrentSupplies < actualConsumption)
        {
            // Erzak bitti, mürettebat morali düşer
            int oldSupplies = CurrentSupplies;
            CurrentSupplies = 0;
            UpdateCrewMorale(-10); // Büyük moral kaybı

            AddLogEntry($"Erzaklar tükendi! {oldSupplies} birim erzak tüketildi. Mürettebat morali düşüyor.");
        }
        else
        {
            CurrentSupplies -= actualConsumption;

            // Erzaklar azalıyorsa uyar
            if (CurrentSupplies < MaxSupplies * 0.2f) // %20'nin altına düştüyse
            {
                AddLogEntry(
                    $"Erzaklar azalıyor! {actualConsumption} birim erzak tüketildi. Kalan: {CurrentSupplies}/{MaxSupplies}");
            }
        }

        UpdatedAt = DateTime.UtcNow;
    }

    // Para yönetimi metodları
    public void AddGold(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Altın miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        Gold += amount;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{amount} altın kazanıldı. Toplam: {Gold} altın");
    }

    public bool TrySpendGold(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Altın miktarı sıfırdan büyük olmalıdır.", nameof(amount));

        if (Gold < amount)
            return false;

        Gold -= amount;

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{amount} altın harcandı. Kalan: {Gold} altın");

        return true;
    }

    // Ekipman yönetimi metodları
    public void EquipItem(Item item, EquipmentSlotType slotType)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item), "Ekipman boş olamaz.");

        if (item.EquipmentSlot != slotType)
            throw new ArgumentException($"Bu item '{slotType}' yuvasına takılamaz.", nameof(slotType));

        if (item.RequiredLevel > Level)
            throw new InvalidOperationException(
                $"Bu ekipmanı kullanmak için en az {item.RequiredLevel}. seviye olmalısınız.");

        // Mevcut yuvadaki ekipmanı kontrol et
        var existingEquipment = Equipment.FirstOrDefault(e => e.SlotType == slotType);

        if (existingEquipment != null)
        {
            // Mevcut ekipmanı çıkar
            UnequipItem(existingEquipment);
        }

        // Yeni ekipmanı tak
        var equipmentSlot = new EquipmentSlot
        {
            ShipId = Id,
            ItemId = item.Id,
            Item = item,
            SlotType = slotType
        };

        Equipment.Add(equipmentSlot);

        // Envanterden kaldır
        RemoveFromInventory(item.Id, 1);

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{item.Name} ekipmanı {slotType} yuvasına takıldı.");
    }

    public void UnequipItem(EquipmentSlot equipmentSlot)
    {
        if (equipmentSlot == null)
            throw new ArgumentNullException(nameof(equipmentSlot), "Ekipman yuvası boş olamaz.");

        if (!Equipment.Contains(equipmentSlot))
            throw new InvalidOperationException("Bu ekipman bu gemiye takılı değil.");

        // Ekipmanı envantera ekle
        AddToInventory(equipmentSlot.Item, 1);

        // Ekipmanı çıkar
        Equipment.Remove(equipmentSlot);

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{equipmentSlot.Item.Name} ekipmanı {equipmentSlot.SlotType} yuvasından çıkarıldı.");
    }

    // Envanter yönetimi metodları
    public void AddToInventory(Item item, int quantity)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item), "Item boş olamaz.");

        if (quantity <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(quantity));

        // Kargo kapasitesini kontrol et
        int totalWeight = quantity * item.Weight;
        if (CurrentCargoLoad + totalWeight > MaxCargoCapacity)
            throw new InvalidOperationException("Yetersiz kargo kapasitesi.");

        // Mevcut envanteri kontrol et
        var existingItem = Inventory.FirstOrDefault(i => i.ItemId == item.Id);

        if (existingItem != null)
        {
            // Mevcut item'ı güncelle
            existingItem.Quantity += quantity;
        }
        else
        {
            // Yeni item ekle
            var inventoryItem = new InventoryItem
            {
                ShipId = Id,
                ItemId = item.Id,
                Item = item,
                Quantity = quantity
            };

            Inventory.Add(inventoryItem);
        }

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{quantity} adet {item.Name} envantere eklendi.");
    }

    public void RemoveFromInventory(int itemId, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(quantity));

        // Mevcut envanteri kontrol et
        var existingItem = Inventory.FirstOrDefault(i => i.ItemId == itemId);

        if (existingItem == null)
            throw new InvalidOperationException("Bu item envanterde mevcut değil.");

        if (existingItem.Quantity < quantity)
            throw new InvalidOperationException(
                $"Envanterde yeterli miktar yok. Mevcut: {existingItem.Quantity}, İstenen: {quantity}");

        // Item'ı güncelle veya kaldır
        if (existingItem.Quantity == quantity)
        {
            Inventory.Remove(existingItem);
        }
        else
        {
            existingItem.Quantity -= quantity;
        }

        UpdatedAt = DateTime.UtcNow;
        AddLogEntry($"{quantity} adet {existingItem.Item.Name} envanterden çıkarıldı.");
    }

    // Gemi günlüğü yönetimi
    private void AddLogEntry(string message)
    {
        var logEntry = new ShipLog
        {
            ShipId = Id,
            Message = message,
            Timestamp = DateTime.UtcNow
        };

        Logs.Add(logEntry);

        // Günlük boyutunu sınırla (son 100 kayıt)
        while (Logs.Count > 100)
        {
            var oldestLog = Logs.OrderBy(l => l.Timestamp).First();
            Logs.Remove(oldestLog);
        }
    }

    // İstatistik hesaplama metodları
    // Not: Kompleks hesaplamalar servis katmanında yapılacak

    // Ekipmanlardan gelen bonusları uygula
    private void ApplyEquipmentBonuses()
    {
        // Ekipmanlardan gelen tüm bonus değerlerini topla
        foreach (var equipmentSlot in Equipment)
        {
            var item = equipmentSlot.Item;

            var bonuses = GetItemBonuses(item);

            // Bonus değerlerini ilgili özelliklere uygula
            // Burada sadece temel özellikler için örnek
            if (bonuses.TryGetValue("HullDurability", out var hullBonus))
            {
                BaseHullDurability = (int)(BaseHullDurability * (1 + hullBonus));
            }

            if (bonuses.TryGetValue("CrewCapacity", out var crewBonus))
            {
                CrewCapacity = (int)(CrewCapacity * (1 + crewBonus));
            }

            if (bonuses.TryGetValue("CargoCapacity", out var cargoBonus))
            {
                MaxCargoCapacity = (int)(MaxCargoCapacity * (1 + cargoBonus));
            }

            // Diğer bonuslar servis katmanında uygulanacak
        }
    }

    private Dictionary<string, float> GetItemBonuses(Item item)
    {
        var bonuses = new Dictionary<string, float>();

        if (string.IsNullOrEmpty(item.StatBonusesJson))
            return bonuses;

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, float>>(item.StatBonusesJson) ?? bonuses;
        }
        catch
        {
            return bonuses;
        }
    }
}