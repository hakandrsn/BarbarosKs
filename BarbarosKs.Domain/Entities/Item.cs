using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities;

/// <summary>
/// MMO oyununda kullanılan eşyaları temsil eden entity sınıfı.
/// Ekipman, tüketilebilir eşyalar, hammaddeler ve özel eşyaları destekler.
/// </summary>
public class Item
{
    #region Constructors

    // EF Core için private constructor
    private Item() { }

    /// <summary>
    /// Yeni bir eşya oluşturur
    /// </summary>
    public Item(string name, ItemType type, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Item name cannot be empty", nameof(name));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Item description cannot be empty", nameof(description));

        Name = name;
        Type = type;
        Description = description;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    #endregion

    #region Properties

    [Key] public int Id { get; private set; }

    [Required, MaxLength(100)] public string Name { get; private set; } = string.Empty;

    [MaxLength(500)] public string Description { get; private set; } = string.Empty;

    [Required] public ItemType Type { get; private set; }

    // --- GÖRSEL ÖZELLİKLER ---
    [MaxLength(200)] public string? Icon { get; private set; } // Icon dosya yolu
    [MaxLength(200)] public string? Sprite { get; private set; } // Sprite dosya yolu
    public int Code { get; private set; } // Unique item code

    // --- TEMEL ÖZELLİKLER ---
    public int RequiredLevel { get; private set; } = 1; // Kullanım için gereken seviye
    public int Weight { get; private set; } = 1; // Ağırlık (kg)
    public int MaxStackSize { get; private set; } = 1; // Maksimum yığın boyutu
    public ItemRarity Rarity { get; private set; } = ItemRarity.Common;

    // --- EKİPMAN ÖZELLİKLERİ ---
    public EquipmentSlotType? EquipmentSlot { get; private set; } // Hangi slota takılır
    public int Durability { get; private set; } = 100; // Dayanıklılık (sadece ekipman için)
    public int MaxDurability { get; private set; } = 100; // Maksimum dayanıklılık

    // --- EKONOMİ ÖZELLİKLERİ ---
    public bool IsTradable { get; private set; } = true; // Ticaret edilebilir mi?
    public bool IsUnique { get; private set; } = false; // Benzersiz eşya mı?
    public bool IsQuestItem { get; private set; } = false; // Görev eşyası mı?
    public int VendorSellPrice { get; private set; } = 0; // NPC satış fiyatı
    public int VendorBuyPrice { get; private set; } = 0; // NPC alış fiyatı

    // --- TÜKETİLEBİLİR ÖZELLİKLER ---
    public bool IsConsumable { get; private set; } = false; // Tüketilebilir mi?
    public int CooldownSeconds { get; private set; } = 0; // Kullanım bekleme süresi
    public int UsageLimit { get; private set; } = -1; // Kullanım limiti (-1 = sınırsız)

    // --- ZAMAN ÖZELLİKLERİ ---
    public DateTime? ExpirationDate { get; private set; } // Son kullanma tarihi
    public bool HasExpiration => ExpirationDate.HasValue;
    public bool IsExpired => HasExpiration && ExpirationDate < DateTime.UtcNow;

    // --- ÖZEL ÖZELLİKLER ---
    /// <summary>
    /// Eşya tipine özel verileri JSON formatında saklar
    /// Örn: {"damage": 50, "healAmount": 100, "buffDuration": 30}
    /// </summary>
    [MaxLength(2000)] public string? PropertiesJson { get; private set; }

    // --- META VERİLER ---
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public bool IsActive { get; private set; } = true; // Oyunda aktif mi?

    #endregion

    #region Business Logic Methods

    /// <summary>
    /// Eşyanın kullanılabilir olup olmadığını kontrol eder
    /// </summary>
    public bool CanBeUsed(int playerLevel)
    {
        if (!IsActive) return false;
        if (IsExpired) return false;
        if (playerLevel < RequiredLevel) return false;
        return true;
    }

    /// <summary>
    /// Eşyanın yığınlanabilir olup olmadığını kontrol eder
    /// </summary>
    public bool IsStackable => MaxStackSize > 1;

    /// <summary>
    /// Eşyanın ekipman olup olmadığını kontrol eder
    /// </summary>
    public bool IsEquipment => EquipmentSlot.HasValue;

    /// <summary>
    /// Eşyanın hasar durumunu kontrol eder
    /// </summary>
    public bool IsBroken => IsEquipment && Durability <= 0;

    /// <summary>
    /// Dayanıklılık yüzdesini hesaplar
    /// </summary>
    public float DurabilityPercentage => MaxDurability > 0 ? (float)Durability / MaxDurability * 100f : 100f;

    /// <summary>
    /// Eşyanın değerini hesaplar (nadirlik ve duruma göre)
    /// </summary>
    public int CalculateValue()
    {
        var baseValue = VendorSellPrice;
        
        // Nadirlik çarpanı
        var rarityMultiplier = Rarity switch
        {
            ItemRarity.Common => 1.0f,
            ItemRarity.Uncommon => 1.5f,
            ItemRarity.Rare => 2.5f,
            ItemRarity.Epic => 4.0f,
            ItemRarity.Legendary => 7.0f,
            ItemRarity.Mythical => 12.0f,
            _ => 1.0f
        };

        // Dayanıklılık çarpanı (sadece ekipman için)
        var durabilityMultiplier = IsEquipment ? DurabilityPercentage / 100f : 1.0f;

        return (int)(baseValue * rarityMultiplier * durabilityMultiplier);
    }

    /// <summary>
    /// Eşya özelliklerini JSON'dan deserialize eder
    /// </summary>
    public T? GetProperties<T>() where T : class
    {
        if (string.IsNullOrEmpty(PropertiesJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(PropertiesJson);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Eşya özelliklerini JSON olarak serialize eder
    /// </summary>
    public void SetProperties<T>(T properties) where T : class
    {
        if (properties == null)
        {
            PropertiesJson = null;
            return;
        }

        try
        {
            PropertiesJson = JsonSerializer.Serialize(properties);
            UpdatedAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to serialize item properties", ex);
        }
    }

    #endregion

    #region Update Methods

    /// <summary>
    /// Eşya bilgilerini günceller
    /// </summary>
    public void UpdateInfo(string? name = null, string? description = null, string? icon = null)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;
        if (!string.IsNullOrWhiteSpace(description))
            Description = description;
        if (!string.IsNullOrWhiteSpace(icon))
            Icon = icon;

        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Dayanıklılığı azaltır
    /// </summary>
    public void ReduceDurability(int amount)
    {
        if (!IsEquipment) return;
        
        Durability = Math.Max(0, Durability - amount);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Dayanıklılığı onarır
    /// </summary>
    public void RepairDurability(int amount)
    {
        if (!IsEquipment) return;
        
        Durability = Math.Min(MaxDurability, Durability + amount);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Dayanıklılığı tamamen onarır
    /// </summary>
    public void FullRepair()
    {
        if (!IsEquipment) return;
        
        Durability = MaxDurability;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Son kullanma tarihi ayarlar
    /// </summary>
    public void SetExpiration(DateTime expirationDate)
    {
        ExpirationDate = expirationDate;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Eşyayı aktif/pasif yapar
    /// </summary>
    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Fiyat bilgilerini günceller
    /// </summary>
    public void UpdatePrices(int sellPrice, int buyPrice)
    {
        VendorSellPrice = Math.Max(0, sellPrice);
        VendorBuyPrice = Math.Max(0, buyPrice);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Item code'unu günceller
    /// </summary>
    public void UpdateCode(int newCode)
    {
        Code = newCode;
        UpdatedAt = DateTime.UtcNow;
    }

    #endregion

    #region Factory Methods

    /// <summary>
    /// Ekipman eşyası oluşturur
    /// </summary>
    public static Item CreateEquipment(string name, string description, EquipmentSlotType slotType, 
        int requiredLevel = 1, ItemRarity rarity = ItemRarity.Common, int durability = 100)
    {
        var item = new Item(name, ItemType.Equipment, description)
        {
            EquipmentSlot = slotType,
            RequiredLevel = requiredLevel,
            Rarity = rarity,
            Durability = durability,
            MaxDurability = durability,
            IsTradable = true
        };
        return item;
    }

    /// <summary>
    /// Tüketilebilir eşya oluşturur
    /// </summary>
    public static Item CreateConsumable(string name, string description, int maxStackSize = 10, 
        int cooldownSeconds = 0, ItemRarity rarity = ItemRarity.Common)
    {
        var item = new Item(name, ItemType.Consumable, description)
        {
            IsConsumable = true,
            MaxStackSize = maxStackSize,
            CooldownSeconds = cooldownSeconds,
            Rarity = rarity,
            Weight = 1,
            IsTradable = true
        };
        return item;
    }

    /// <summary>
    /// Hammadde eşyası oluşturur
    /// </summary>
    public static Item CreateMaterial(string name, string description, int maxStackSize = 50, 
        ItemRarity rarity = ItemRarity.Common)
    {
        var item = new Item(name, ItemType.Material, description)
        {
            MaxStackSize = maxStackSize,
            Rarity = rarity,
            Weight = 1,
            IsTradable = true
        };
        return item;
    }

    /// <summary>
    /// Görev eşyası oluşturur
    /// </summary>
    public static Item CreateQuestItem(string name, string description)
    {
        var item = new Item(name, ItemType.QuestItem, description)
        {
            IsQuestItem = true,
            IsTradable = false,
            IsUnique = true,
            MaxStackSize = 1
        };
        return item;
    }

    /// <summary>
    /// Cannonball (cephane) oluşturur - Unity'de envanterde değil, cephane bölümünde gözükür
    /// </summary>
    public static Item CreateCannonball(string name, string description, int damage, 
        int maxStackSize = 100, ItemRarity rarity = ItemRarity.Common, int weight = 2)
    {
        var item = new Item(name, ItemType.Cannonball, description)
        {
            IsConsumable = true,        // Her ateşte tüketilir
            MaxStackSize = maxStackSize, // Cephane kapasitesi
            Rarity = rarity,
            Weight = weight,
            IsTradable = true,
            IsUnique = false,
            IsQuestItem = false,
            VendorSellPrice = damage * 2,  // Hasar bazlı fiyatlama
            VendorBuyPrice = damage,
            CooldownSeconds = 0,        // Ateş hızı ship'e bağlı
            UsageLimit = -1,           // Sınırsız kullanım (stack bitene kadar)
            RequiredLevel = 1, // Hasar bazlı seviye
            
            // Cannonball özel özellikleri JSON'da
            PropertiesJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                damage = damage,
                projectileType = "cannonball",
                category = "ammunition",  // Unity'de ammunition bölümünde göster
                isStackable = true,
                consumeOnUse = true,
                
                // Ateş özellikleri (ship'e göre değişecek)
                baseRange = 100,
                baseSpeed = 75,
                baseAccuracy = 0.85f,
                
                // Görsel/ses efektleri
                impactEffect = "explosion_medium",
                trailEffect = "cannonball_trail",
                fireSound = "cannon_fire",
                impactSound = "explosion_impact"
            })
        };
        return item;
    }

    #endregion
}