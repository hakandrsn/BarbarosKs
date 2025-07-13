using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Numerics;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Oyuncunun kontrol ettiği, seviye atlayan, savaşan ve ilerleme kaydeden ana oynanabilir varlık.
    /// Tüm oyun mekaniği istatistikleri ve operasyonları bu sınıf üzerinde toplanır.
    /// </summary>
    public class Ship
    {
        private Ship()
        {
        } // EF Core için

        public Ship(string name, ShipType type, Guid playerId, Guid accountId)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));

            Name = name;
            Type = type;
            PlayerId = playerId;
            AccountId =accountId;

            // Gemi tipine göre başlangıç statlarını ve can/vigor değerlerini ata
            InitializeStatsByType(type);
            CurrentHull = MaxHull;
            CurrentVigor = MaxVigor;

            Level = 1;
            Experience = 0;

            // Başlangıç pozisyonunu ve rotasyonunu ayarla
            Position = Vector3.Zero;
            Rotation = Quaternion.Identity;

            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;

            IsActive = true;
            IsDocked = true;
            IsInCombat = false;
        }

        #region Özellikler

        [Key] public Guid Id { get; private set; } = Guid.NewGuid();
        [Required, MaxLength(100)] public string Name { get; private set; } = null!;
        [Required] public ShipType Type { get; private set; } // Örn: "Gonzales", "Marta"

        // --- POZİSYON ve ROTASYON ---

        // EF Core'un veritabanına kaydedeceği basit (primitive) tipler.
        public float PositionX { get; private set; }
        public float PositionY { get; private set; }
        public float PositionZ { get; private set; }

        public float RotationX { get; private set; }
        public float RotationY { get; private set; }
        public float RotationZ { get; private set; }
        public float RotationW { get; private set; }

        /// <summary>
        /// Bu özellik, C# kodumuzda rahatça kullanmamız içindir.
        /// [NotMapped] etiketi, EF Core'a "bu özelliği veritabanında bir kolon olarak oluşturmaya çalışma" der.
        /// Değeri, alttaki X, Y, Z özelliklerinden anlık olarak hesaplanır.
        /// </summary>
        [NotMapped]
        public Vector3 Position
        {
            get => new Vector3(PositionX, PositionY, PositionZ);
            private set
            {
                PositionX = value.X;
                PositionY = value.Y;
                PositionZ = value.Z;
            }
        }

        [NotMapped]
        public Quaternion Rotation
        {
            get => new Quaternion(RotationX, RotationY, RotationZ, RotationW);
            private set
            {
                RotationX = value.X;
                RotationY = value.Y;
                RotationZ = value.Z;
                RotationW = value.W;
            }
        }

        public bool IsActive { get; private set; }

        // --- TEMEL STATLAR ---
        public int CurrentHull { get; private set; } // Can Puanı (HP)
        public int MaxHull { get; private set; } // Can Puanı (HP)
        public int CurrentVigor { get; private set; } // Yetenek Enerjisi (Mana)
        public int MaxVigor { get; private set; } // Yetenek Enerjisi (Mana)

        // --- SAVAŞ STATLARı ---
        public float AttackPower { get; private set; } // Normal saldırı gücü

        public float
            AttackRate { get; private set; } // Saldırı hızı (saniye cinsinden ateş aralığı) - Varsayılan: 15 saniye

        public float Range { get; private set; } // Menzili (saniye cinsinden)
        public float Cooldown { get; private set; }
        public float Armor { get; private set; } // Zırh (gelen hasarı azaltma oranı %)
        public float Speed { get; private set; } // Hız
        public float Maneuverability { get; private set; } // Manevra Kabiliyeti
        public float CannonPower { get; private set; } // Normal top gücü (çarpan)
        public float HitRate { get; private set; } // Normal top isabet oranı (%)
        public float CriticalHitChance { get; private set; } // Normal top kritik vuruş şansı (%)
        public float CriticalHitDamage { get; private set; } // Normal top kritik vuruş hasarı (çarpan)
        public float SkillPower { get; private set; } // Yetenek gücü (çarpan)
        public float SkillCooldownReduction { get; private set; } // Yetenek bekleme süresi azaltma (%)
        public float DodgeChance { get; private set; } // Kaçınma şansı (%)

        // --- ŞİFA TOPU STATLARı ---
        public float HealingPower { get; private set; } // Şifa gücü (temel şifa miktarı)
        public float HealingCannonPower { get; private set; } // Şifa topu gücü (çarpan)
        public float HealingHitRate { get; private set; } // Şifa topu isabet oranı (%)
        public float HealingCriticalChance { get; private set; } // Şifa topu kritik şansı (%)
        public float HealingCriticalMultiplier { get; private set; } // Şifa topu kritik çarpanı
        public float HealingRange { get; private set; } // Şifa topu menzili

        // --- TİCARET VE KEŞİF STATLARı ---
        public int TradeCapacity { get; private set; } // Ticaret Kapasitesi
        public float ExplorationRange { get; private set; } // Keşif Menzili

        // --- İLERLEME (PROGRESSION) ---
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; } = 0;
        public int RequiredExperienceForNextLevel => (int)(Level * 1000 * 1.25);

        // --- GEMİYE ÖZEL PARA BİRİMİ ---
        public int Gold { get; private set; } = 0;

        public int Silver { get; private set; } = 5000;

        // --- DURUM ---
        public bool IsInCombat { get; private set; } = false;
        public bool IsDocked { get; private set; } = true; // Limanda mı?
        public bool IsSinking => CurrentHull <= 0;

        // --- SAVAŞ İSTATİSTİKLERİ ---
        public int Victories { get; private set; } = 0;
        public int Defeats { get; private set; } = 0;

        // --- AMBAR (HOLD) SİSTEMİ ---
        public int MaxHoldWeight { get; private set; } = 100; // Kg
        public int CurrentHoldWeight => Hold.Sum(i => i.Quantity * i.Item.Weight);
        public ICollection<InventoryItem> Hold { get; private set; } = new List<InventoryItem>();

        // --- GÜLLE SİSTEMİ ---
        public int? ActiveCannonballTypeId { get; private set; } // Aktif olarak seçili gülle tipi ID'si

        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        // --- OYUNCU İLİŞKİSİ ---
        
        [Required]
        public Guid AccountId { get; private set; }
        
        [Required] public Guid PlayerId { get; private set; }
        [ForeignKey(nameof(PlayerId))] public Player? Player { get; private set; }

        // --- TAYFA İLİŞKİSİ ---
        public ICollection<ShipCrew> Crew { get; private set; } = new List<ShipCrew>();
        public ICollection<EquipmentSlot> Equipment { get; private set; } = new List<EquipmentSlot>();
        
        // --- CANNONBALL ENVANTERİ ---
        public ICollection<ShipCannonballInventory> CannonballInventory { get; private set; } = new List<ShipCannonballInventory>();
        
        // --- CREW ENVANTERİ ---
        public ICollection<ShipCrewInventory> CrewInventory { get; private set; } = new List<ShipCrewInventory>();

        #endregion

        // --- METOTLAR (İŞ MANTIKLARI) ---

        #region Durum ve Aktivasyon

        public void Activate()
        {
            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Geminin en son bilinen pozisyonunu ve rotasyonunu günceller.
        /// Oyuncu oyundan çıkarken veya periyodik olarak çağrılır.
        /// </summary>
        public void UpdateTransform(Vector3 position, Quaternion rotation)
        {
            this.Position = position; // NotMapped olan property'yi set ediyoruz
            this.Rotation = rotation; // Bu da alttaki float değerlerini otomatik günceller
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Can ve Vigor Yönetimi

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsSinking) return;
            CurrentHull = Math.Max(0, CurrentHull - amount);
            UpdatedAt = DateTime.UtcNow;
        }

        public void Repair(int amount)
        {
            if (amount <= 0 || IsSinking) return;
            CurrentHull = Math.Min(CurrentHull + amount, MaxHull);
            UpdatedAt = DateTime.UtcNow;
        }

        public bool TrySpendVigor(int amount)
        {
            if (amount <= 0 || CurrentVigor < amount) return false;
            CurrentVigor -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public void RestoreVigor(int amount)
        {
            if (amount <= 0 || IsSinking) return;
            CurrentVigor = Math.Min(CurrentVigor + amount, MaxVigor);
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region İlerleme ve Savaş Sonuçları

        public void AddExperience(int amount)
        {
            if (amount <= 0 || IsSinking) return;
            Experience += amount;
            while (Experience >= RequiredExperienceForNextLevel) LevelUp();
            UpdatedAt = DateTime.UtcNow;
        }

        private void LevelUp()
        {
            Experience -= RequiredExperienceForNextLevel;
            Level++;
            InitializeStatsByType(this.Type); // Seviye atlayınca statları yeniden ata
            CurrentHull = MaxHull; // Canı doldur
            CurrentVigor = MaxVigor; // Vigor'u doldur
            UpdatedAt = DateTime.UtcNow;
        }

        public void RecordVictory(int goldEarned, int experienceGained)
        {
            Victories++;
            AddGold(goldEarned);
            AddExperience(experienceGained);
        }

        public void RecordDefeat()
        {
            Defeats++;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Ambar ve Gülle Yönetimi

        public void AddToHold(Item item, int quantity)
        {
            if (item == null || quantity <= 0) throw new ArgumentException("Geçersiz item veya miktar.");
            if (CurrentHoldWeight + (item.Weight * quantity) > MaxHoldWeight)
                throw new InvalidOperationException("Ambarda yeterli yer yok.");

            var existingItem = Hold.FirstOrDefault(i => i.ItemId == item.Id);
            if (existingItem != null)
                existingItem.AddQuantity(quantity);
            else
                Hold.Add(new InventoryItem(Id, item.Id, quantity));

            UpdatedAt = DateTime.UtcNow;
        }

        public bool TryRemoveFromHold(int itemId, int quantity)
        {
            // ... Miktarı kontrol et ve envanterden çıkar ...
            return true;
        }

        /// <summary>
        /// Belirtilen gülle tipini aktif olarak kuşanır.
        /// </summary>
        public void EquipCannonball(string cannonballItemType)
        {
            // Oyuncunun ambarda bu gülle türünden olup olmadığını kontrol et
            // var cannonballInHold = Hold.FirstOrDefault(i => i.Item.Type == "Cannonball" && i.Item.Identifier == cannonballItemType);
            // if (cannonballInHold == null || cannonballInHold.Quantity <= 0)
            //     throw new InvalidOperationException("Bu gülle ambarınızda mevcut değil.");

            ActiveCannonballTypeId = int.Parse(cannonballItemType);
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Aktif olan gülleden bir adet kullanır ve ambardan eksiltir.
        /// </summary>
        public bool TryFireCannonball()
        {
            if (!ActiveCannonballTypeId.HasValue) return false;

            // İlgili gülle item'ını ambarda bul ve miktarını azalt.
            // if(TryRemoveFromHold(activeCannonballItemId, 1)) { ... }

            return true;
        }

        #endregion

        #region Stat Hesaplamaları

        /// <summary>
        /// Gemi tipine ve seviyesine göre temel statları (can, vigor, kargo vb.) ayarlar.
        /// Her kaptan tipi farklı özellikler ve bonuslar sağlar.
        /// Bu metot, gemi ilk oluşturulduğunda ve seviye atladığında çağrılır.
        /// </summary>
        private void InitializeStatsByType(ShipType shipType)
        {
            // Temel statları hesapla (seviye bazlı)
            var baseAttackPower = 5f + (Level * 0.02f);
            var baseAttackRate =
                15f - (Level * 0.05f); // Saldırı aralığı - varsayılan 15 saniye, seviye başına -0.05 saniye (hızlanır)
            var baseMaxHull = 200 + (Level * 32);
            var baseArmor = 7f + (Level * 0.08f);
            var baseSpeed = 2f + (Level * 0.05f);
            var baseManeuverability = 200f + (Level * 10f);
            var baseCannonPower = 1f + (Level * 0.005f);
            var baseHitRate = 70f + (Level * 0.2f);
            var baseCriticalHitChance = 5f + (Level * 0.03f);
            var baseCriticalHitDamage = 1.1f + (Level * 0.005f);
            var baseSkillPower = 1f + (Level * 0.004f);
            var baseSkillCooldownReduction = 0f + (Level * 0.2f);
            var baseTradeCapacity = 200 + (Level * 5);
            var baseExplorationRange = 50f + (Level * 0.25f);
            var baseDodgeChance = 1f + (Level * 0.01f);

            // Şifa topu temel statları
            var baseHealingPower = 3f + (Level * 0.015f);
            var baseHealingCannonPower = 1f + (Level * 0.004f);
            var baseHealingHitRate = 75f + (Level * 0.15f);
            var baseHealingCriticalChance = 3f + (Level * 0.02f);
            var baseHealingCriticalMultiplier = 1.2f + (Level * 0.003f);
            var baseHealingRange = 40f + (Level * 0.2f);
            var baseRange = 20f + (Level * 0.005f);

            // Gemi tipine göre özelleştirmeler ve bonuslar
            switch (shipType)
            {
                case ShipType.Gonzales: // Speedy - Hızlı hareket, düşük yük kapasitesi ve saldırı
                    MaxHull = (int)baseMaxHull;
                    MaxVigor = 100 + (Level * 8);
                    AttackPower = baseAttackPower * 0.98f; // -2% saldırı gücü
                    AttackRate = baseAttackRate * 0.92f; // -8% ateş aralığı (daha hızlı ateş - hızlı gemi)
                    Armor = baseArmor;
                    Speed = baseSpeed * 1.05f; // +5% temel hareket hızı
                    Maneuverability = baseManeuverability;
                    CannonPower = baseCannonPower;
                    HitRate = baseHitRate;
                    CriticalHitChance = baseCriticalHitChance;
                    CriticalHitDamage = baseCriticalHitDamage;
                    SkillPower = baseSkillPower;
                    SkillCooldownReduction = baseSkillCooldownReduction;
                    // Şifa topu statları (normal seviyede)
                    HealingPower = baseHealingPower;
                    HealingCannonPower = baseHealingCannonPower;
                    HealingHitRate = baseHealingHitRate;
                    HealingCriticalChance = baseHealingCriticalChance;
                    HealingCriticalMultiplier = baseHealingCriticalMultiplier;
                    HealingRange = baseHealingRange;
                    TradeCapacity = (int)(baseTradeCapacity * 0.95f); // -5% gemi yük kapasitesi
                    MaxHoldWeight = (int)(TradeCapacity * 0.5f);
                    ExplorationRange = baseExplorationRange;
                    DodgeChance = baseDodgeChance;
                    Range = baseRange * 1.05f;
                    break;

                case ShipType.Marta: // Healer - Şifa odaklı, yük kapasitesi artışı
                    MaxHull = (int)baseMaxHull;
                    MaxVigor = 120 + (Level * 10); // Şifa için daha fazla mana
                    AttackPower = baseAttackPower; // Normal saldırı
                    AttackRate = baseAttackRate * 1.05f; // +5% ateş aralığı (daha yavaş ateş - healer focus)
                    Armor = baseArmor;
                    Speed = baseSpeed;
                    Maneuverability = baseManeuverability;
                    CannonPower = baseCannonPower;
                    HitRate = baseHitRate;
                    CriticalHitChance = baseCriticalHitChance;
                    CriticalHitDamage = baseCriticalHitDamage;
                    SkillPower = baseSkillPower * 1.03f; // +3% temel şifa hasarı (skill power olarak)
                    SkillCooldownReduction = baseSkillCooldownReduction + 15f; // Şifa topu yükleme süresi -15%
                    // Şifa topu statları (healer bonusları ile)
                    HealingPower = baseHealingPower * 1.15f; // +15% şifa gücü
                    HealingCannonPower = baseHealingCannonPower * 1.10f; // +10% şifa topu gücü
                    HealingHitRate = baseHealingHitRate * 1.05f; // +5% şifa topu isabet oranı
                    HealingCriticalChance = baseHealingCriticalChance * 1.20f; // +20% şifa kritik şansı
                    HealingCriticalMultiplier = baseHealingCriticalMultiplier * 1.05f; // +5% şifa kritik çarpanı
                    HealingRange = baseHealingRange * 1.10f; // +10% şifa menzili
                    TradeCapacity = (int)(baseTradeCapacity * 1.05f); // +5% gemi yük kapasitesi
                    MaxHoldWeight = (int)(TradeCapacity * 0.5f);
                    ExplorationRange = baseExplorationRange;
                    DodgeChance = baseDodgeChance;
                    Range = baseRange;
                    break;

                case ShipType.Aziz: // Merchant - Ticaret odaklı, düşük saldırı
                    MaxHull = (int)baseMaxHull;
                    MaxVigor = 90 + (Level * 7);
                    AttackPower = baseAttackPower * 0.95f; // -5% saldırı gücü
                    AttackRate = baseAttackRate * 1.08f; // +8% ateş aralığı (daha yavaş ateş - merchant focus)
                    Armor = baseArmor;
                    Speed = baseSpeed;
                    Maneuverability = baseManeuverability;
                    CannonPower = baseCannonPower;
                    HitRate = baseHitRate;
                    CriticalHitChance = baseCriticalHitChance;
                    CriticalHitDamage = baseCriticalHitDamage;
                    SkillPower = baseSkillPower;
                    SkillCooldownReduction = baseSkillCooldownReduction;
                    // Şifa topu statları (normal seviyede)
                    HealingPower = baseHealingPower;
                    HealingCannonPower = baseHealingCannonPower;
                    HealingHitRate = baseHealingHitRate;
                    HealingCriticalChance = baseHealingCriticalChance;
                    HealingCriticalMultiplier = baseHealingCriticalMultiplier;
                    HealingRange = baseHealingRange;
                    TradeCapacity = (int)(baseTradeCapacity * 1.10f); // +10% gemi yük kapasitesi
                    MaxHoldWeight = (int)(TradeCapacity * 0.6f); // Ticaret için daha fazla ağırlık
                    ExplorationRange = baseExplorationRange;
                    DodgeChance = baseDodgeChance * 1.01f; // +1% item düşürme ihtimali (dodge olarak temsil)
                    Range = baseRange;
                    break;

                case ShipType.Zoro: // Fighter - Savaş odaklı, yavaş ama güçlü
                    MaxHull = (int)baseMaxHull;
                    MaxVigor = 110 + (Level * 9);
                    AttackPower = baseAttackPower * 1.02f; // +2% temel saldırı gücü
                    AttackRate = baseAttackRate * 0.88f; // -12% ateş aralığı (çok hızlı ateş - fighter focus)
                    Armor = baseArmor;
                    Speed = baseSpeed - 2f; // -2 temel hareket hızı
                    Maneuverability = baseManeuverability;
                    CannonPower = baseCannonPower;
                    HitRate = baseHitRate;
                    CriticalHitChance = baseCriticalHitChance;
                    CriticalHitDamage = baseCriticalHitDamage;
                    SkillPower = baseSkillPower;
                    SkillCooldownReduction = baseSkillCooldownReduction;
                    // Şifa topu statları (normal seviyede)
                    HealingPower = baseHealingPower;
                    HealingCannonPower = baseHealingCannonPower;
                    HealingHitRate = baseHealingHitRate;
                    HealingCriticalChance = baseHealingCriticalChance;
                    HealingCriticalMultiplier = baseHealingCriticalMultiplier;
                    HealingRange = baseHealingRange;
                    TradeCapacity = (int)(baseTradeCapacity * 1.05f); // +5% gemi yük kapasitesi
                    MaxHoldWeight = (int)(TradeCapacity * 0.5f);
                    ExplorationRange = baseExplorationRange + 10f; // +10 saldırı menzili (exploration olarak temsil)
                    DodgeChance = baseDodgeChance;
                    Range = baseRange;
                    break;

                case ShipType.Bazengineer: // Engineer - Dayanıklılık ve tamir odaklı
                    MaxHull = (int)(baseMaxHull * 1.10f); // +10% dayanıklılık
                    MaxVigor = (int)((100 + (Level * 8)) * 1.10f); // +10% mana
                    AttackPower = baseAttackPower;
                    AttackRate = baseAttackRate; // Normal ateş aralığı (engineer focus)
                    Armor = baseArmor;
                    Speed = baseSpeed;
                    Maneuverability = baseManeuverability;
                    CannonPower = baseCannonPower;
                    HitRate = baseHitRate;
                    CriticalHitChance = baseCriticalHitChance;
                    CriticalHitDamage = baseCriticalHitDamage;
                    SkillPower = baseSkillPower * 1.07f; // +7% tamir hızı (skill power olarak)
                    SkillCooldownReduction = baseSkillCooldownReduction + 15f; // Dayanıklılık tüketimi -15%
                    // Şifa topu statları (normal seviyede)
                    HealingPower = baseHealingPower;
                    HealingCannonPower = baseHealingCannonPower;
                    HealingHitRate = baseHealingHitRate;
                    HealingCriticalChance = baseHealingCriticalChance;
                    HealingCriticalMultiplier = baseHealingCriticalMultiplier;
                    HealingRange = baseHealingRange;
                    TradeCapacity = (int)baseTradeCapacity;
                    MaxHoldWeight = (int)(TradeCapacity * 0.5f);
                    ExplorationRange = baseExplorationRange;
                    DodgeChance = baseDodgeChance;
                    Range = baseRange * 1.03f;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(shipType), shipType, null);
            }

            // Maksimum değerleri kontrol et
            AttackPower = Math.Min(AttackPower, 25f);
            AttackRate = Math.Max(AttackRate, 2f); // Minimum 2 saniye ateş aralığı
            Armor = Math.Min(Armor, 15f);
            Speed = Math.Min(Speed, 15f);
            Maneuverability = Math.Min(Maneuverability, 1000f);
            CannonPower = Math.Min(CannonPower, 1.5f);
            HitRate = Math.Min(HitRate, 90f);
            CriticalHitChance = Math.Min(CriticalHitChance, 8f);
            CriticalHitDamage = Math.Min(CriticalHitDamage, 1.6f);
            SkillPower = Math.Min(SkillPower, 1.4f);
            SkillCooldownReduction = Math.Min(SkillCooldownReduction, 20f);
            TradeCapacity = Math.Min(TradeCapacity, 700);
            ExplorationRange = Math.Min(ExplorationRange, 75f);
            DodgeChance = Math.Min(DodgeChance, 2f);
            Range = Math.Min(Range, 40f);

            // Şifa topu maksimum değerleri kontrol et
            HealingPower = Math.Min(HealingPower, 15f);
            HealingCannonPower = Math.Min(HealingCannonPower, 1.4f);
            HealingHitRate = Math.Min(HealingHitRate, 95f);
            HealingCriticalChance = Math.Min(HealingCriticalChance, 6f);
            HealingCriticalMultiplier = Math.Min(HealingCriticalMultiplier, 1.5f);
            HealingRange = Math.Min(HealingRange, 60f);

            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Yeni Stat Sistemi - Cache'li ve Optimized

        // Cache fields
        private ShipStats? _cachedStats;
        private AllStatBonuses? _cachedEquipmentBonuses;
        private AllStatBonuses? _cachedCrewBonuses;
        private CannonballBonuses? _cachedCannonballBonuses;
        private DateTime _lastStatsUpdate = DateTime.MinValue;

        /// <summary>
        /// Ana metot - Tüm statları hesaplar ve cache'ler (GameServer için)
        /// </summary>
        public ShipStats GetCalculatedStats()
        {
            // Cache geçerliyse direkt döndür
            if (_cachedStats != null && _lastStatsUpdate > UpdatedAt)
                return _cachedStats;

            // Base statları al
            var baseStats = GetBaseStats();

            // Tüm bonusları hesapla
            var totalBonuses = CalculateAllBonuses();

            // Cannonball bonuslarını al
            var cannonballBonuses = GetCannonballBonuses();

            // Final statları hesapla
            _cachedStats = ApplyBonusesToStats(baseStats, totalBonuses, cannonballBonuses);
            _lastStatsUpdate = DateTime.UtcNow;

            return _cachedStats;
        }

        /// <summary>
        /// Sadece gülle değiştiğinde çağrılır - Performance optimization
        /// </summary>
        public ShipStats GetCalculatedStatsWithNewCannonball()
        {
            if (_cachedStats == null)
                return GetCalculatedStats();

            // Sadece cannonball bonuslarını yeniden hesapla
            var newCannonballBonuses = GetCannonballBonuses();
            _cachedCannonballBonuses = newCannonballBonuses;

            // Eski statları al ve cannonball kısmını güncelle
            var updatedStats = _cachedStats.Copy();
            updatedStats.CannonballDamage = newCannonballBonuses.DamageBonus;
            updatedStats.CannonballRangeBonus = newCannonballBonuses.RangeBonus;
            updatedStats.CannonballAccuracyBonus = newCannonballBonuses.AccuracyBonus;
            updatedStats.CannonballCriticalBonus = newCannonballBonuses.CriticalChanceBonus;

            _cachedStats = updatedStats;
            return _cachedStats;
        }

        /// <summary>
        /// Gemi tipine göre base statları hesaplar
        /// </summary>
        private ShipStats GetBaseStats()
        {
            // InitializeStatsByType metodundan base değerleri al
            var tempShip = new Ship("temp", Type, Guid.Empty, Guid.Empty);
            tempShip.Level = this.Level;
            tempShip.InitializeStatsByType(Type);

            return new ShipStats
            {
                AttackPower = tempShip.AttackPower,
                AttackRate = tempShip.AttackRate,
                Range = tempShip.Range,
                Cooldown = tempShip.Cooldown,
                Armor = tempShip.Armor,
                Speed = tempShip.Speed,
                Maneuverability = tempShip.Maneuverability,
                CannonPower = tempShip.CannonPower,
                HitRate = tempShip.HitRate,
                CriticalHitChance = tempShip.CriticalHitChance,
                CriticalHitDamage = tempShip.CriticalHitDamage,
                SkillPower = tempShip.SkillPower,
                SkillCooldownReduction = tempShip.SkillCooldownReduction,
                DodgeChance = tempShip.DodgeChance,
                HealingPower = tempShip.HealingPower,
                HealingCannonPower = tempShip.HealingCannonPower,
                HealingHitRate = tempShip.HealingHitRate,
                HealingCriticalChance = tempShip.HealingCriticalChance,
                HealingCriticalMultiplier = tempShip.HealingCriticalMultiplier,
                HealingRange = tempShip.HealingRange,
                MaxHull = tempShip.MaxHull,
                MaxVigor = tempShip.MaxVigor,
                TradeCapacity = tempShip.TradeCapacity,
                ExplorationRange = tempShip.ExplorationRange,
                BaseHitChance = 80f // Default %80 hit chance
            };
        }

        /// <summary>
        /// Tüm bonusları toplar (Equipment + Crew)
        /// </summary>
        private AllStatBonuses CalculateAllBonuses()
        {
            var equipmentBonuses = CalculateEquipmentBonuses();
            var crewBonuses = CalculateCrewBonuses();

            return equipmentBonuses + crewBonuses;
        }

        /// <summary>
        /// Ekipman bonuslarını hesaplar
        /// </summary>
        private AllStatBonuses CalculateEquipmentBonuses()
        {
            if (_cachedEquipmentBonuses != null && _lastStatsUpdate > UpdatedAt)
                return _cachedEquipmentBonuses;

            var totalBonuses = new AllStatBonuses();

            foreach (var equipment in Equipment.Where(e => e.Item != null))
            {
                var itemProperties = equipment.Item.GetProperties<ItemProperties>();
                if (itemProperties?.IsActive == true)
                {
                    totalBonuses += itemProperties.ToStatBonuses();
                }
            }

            _cachedEquipmentBonuses = totalBonuses;
            return totalBonuses;
        }

        /// <summary>
        /// Tayfa bonuslarını hesaplar
        /// </summary>
        private AllStatBonuses CalculateCrewBonuses()
        {
            if (_cachedCrewBonuses != null && _lastStatsUpdate > UpdatedAt)
                return _cachedCrewBonuses;

            var totalBonuses = new AllStatBonuses();

            if (Crew == null || !Crew.Any())
            {
                _cachedCrewBonuses = totalBonuses;
                return totalBonuses;
            }

            foreach (var crewMember in Crew.Where(c => c.IsActive && c.CanWork()))
            {
                var bonuses = crewMember.GetEffectiveBonuses();
                if (bonuses == null) continue;

                // CrewProperties'i AllStatBonuses'a dönüştür (flat bonus olarak)
                totalBonuses.AttackPower += new StatBonus(bonuses.AttackPower, 0f);
                totalBonuses.Armor += new StatBonus(bonuses.Armor, 0f);
                totalBonuses.Speed += new StatBonus(bonuses.Speed, 0f);
                totalBonuses.Maneuverability += new StatBonus(bonuses.Maneuverability, 0f);
                totalBonuses.CannonPower += new StatBonus(bonuses.CannonPower, 0f);
                totalBonuses.HitRate += new StatBonus(bonuses.HitRate, 0f);
                totalBonuses.CriticalHitChance += new StatBonus(bonuses.CriticalHitChance, 0f);
                totalBonuses.CriticalHitDamage += new StatBonus(bonuses.CriticalHitDamage, 0f);
                totalBonuses.SkillPower += new StatBonus(bonuses.SkillPower, 0f);
                totalBonuses.SkillCooldownReduction += new StatBonus(bonuses.SkillCooldownReduction, 0f);
                totalBonuses.DodgeChance += new StatBonus(bonuses.DodgeChance, 0f);
                totalBonuses.HealingPower += new StatBonus(bonuses.HealingPower, 0f);
                totalBonuses.HealingCannonPower += new StatBonus(bonuses.HealingCannonPower, 0f);
                totalBonuses.HealingHitRate += new StatBonus(bonuses.HealingHitRate, 0f);
                totalBonuses.HealingCriticalChance += new StatBonus(bonuses.HealingCriticalChance, 0f);
                totalBonuses.HealingCriticalMultiplier += new StatBonus(bonuses.HealingCriticalMultiplier, 0f);
                totalBonuses.HealingRange += new StatBonus(bonuses.HealingRange, 0f);
                totalBonuses.MaxHull += new StatBonus(bonuses.MaxHull, 0f);
                totalBonuses.MaxVigor += new StatBonus(bonuses.MaxVigor, 0f);
                totalBonuses.TradeCapacity += new StatBonus(bonuses.TradeCapacity, 0f);
                totalBonuses.ExplorationRange += new StatBonus(bonuses.ExplorationRange, 0f);
            }

            _cachedCrewBonuses = totalBonuses;
            return totalBonuses;
        }

        /// <summary>
        /// Base stats + bonusları = Final stats
        /// </summary>
        private ShipStats ApplyBonusesToStats(ShipStats baseStats, AllStatBonuses bonuses, CannonballBonuses cannonballBonuses)
        {
            return new ShipStats
            {
                AttackPower = bonuses.AttackPower.ApplyToBase(baseStats.AttackPower),
                AttackRate = bonuses.AttackRate.ApplyToBase(baseStats.AttackRate),
                Range = bonuses.Range.ApplyToBase(baseStats.Range),
                Cooldown = bonuses.Cooldown.ApplyToBase(baseStats.Cooldown),
                Armor = bonuses.Armor.ApplyToBase(baseStats.Armor),
                Speed = bonuses.Speed.ApplyToBase(baseStats.Speed),
                Maneuverability = bonuses.Maneuverability.ApplyToBase(baseStats.Maneuverability),
                CannonPower = bonuses.CannonPower.ApplyToBase(baseStats.CannonPower),
                HitRate = bonuses.HitRate.ApplyToBase(baseStats.HitRate),
                CriticalHitChance = bonuses.CriticalHitChance.ApplyToBase(baseStats.CriticalHitChance),
                CriticalHitDamage = bonuses.CriticalHitDamage.ApplyToBase(baseStats.CriticalHitDamage),
                SkillPower = bonuses.SkillPower.ApplyToBase(baseStats.SkillPower),
                SkillCooldownReduction = bonuses.SkillCooldownReduction.ApplyToBase(baseStats.SkillCooldownReduction),
                DodgeChance = bonuses.DodgeChance.ApplyToBase(baseStats.DodgeChance),
                HealingPower = bonuses.HealingPower.ApplyToBase(baseStats.HealingPower),
                HealingCannonPower = bonuses.HealingCannonPower.ApplyToBase(baseStats.HealingCannonPower),
                HealingHitRate = bonuses.HealingHitRate.ApplyToBase(baseStats.HealingHitRate),
                HealingCriticalChance = bonuses.HealingCriticalChance.ApplyToBase(baseStats.HealingCriticalChance),
                HealingCriticalMultiplier = bonuses.HealingCriticalMultiplier.ApplyToBase(baseStats.HealingCriticalMultiplier),
                HealingRange = bonuses.HealingRange.ApplyToBase(baseStats.HealingRange),
                MaxHull = (int)bonuses.MaxHull.ApplyToBase(baseStats.MaxHull),
                MaxVigor = (int)bonuses.MaxVigor.ApplyToBase(baseStats.MaxVigor),
                TradeCapacity = (int)bonuses.TradeCapacity.ApplyToBase(baseStats.TradeCapacity),
                ExplorationRange = bonuses.ExplorationRange.ApplyToBase(baseStats.ExplorationRange),
                
                // Cannonball bonusları
                CannonballDamage = cannonballBonuses.DamageBonus,
                CannonballRangeBonus = cannonballBonuses.RangeBonus,
                CannonballAccuracyBonus = cannonballBonuses.AccuracyBonus,
                CannonballCriticalBonus = cannonballBonuses.CriticalChanceBonus,
                
                BaseHitChance = 80f // Default %80 hit chance
            };
        }

        /// <summary>
        /// Cache'i invalidate eder (ekipman/tayfa değiştiğinde)
        /// </summary>
        public void InvalidateStatsCache()
        {
            _cachedStats = null;
            _cachedEquipmentBonuses = null;
            _cachedCrewBonuses = null;
            _lastStatsUpdate = DateTime.MinValue;
            UpdatedAt = DateTime.UtcNow;
        }

        #region Legacy Methods - Yeni sistemden statları alır

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam saldırı gücünü döner
        /// </summary>
        public float GetTotalAttackPower()
        {
            return GetCalculatedStats().AttackPower;
        }

        /// <summary>
        /// Ekipman bonusları ile birlikte toplam saldırı hızını döner (saniye cinsinden ateş aralığı)
        /// 15 = 15 saniyede bir ateş, ekipmanlarla minimum 2 saniyeye kadar düşebilir
        /// </summary>
        public float GetTotalAttackRate()
        {
            return GetCalculatedStats().AttackRate;
        }

        public float GetTotalCooldown()
        {
            return GetCalculatedStats().Cooldown;
        }

        /// <summary>
        /// Tayfa ve ekipman bonusları ile birlikte toplam zırhı döner
        /// </summary>
        public float GetTotalArmor()
        {
            return GetCalculatedStats().Armor;
        }

        /// <summary>
        /// Tayfa ve ekipman bonusları ile birlikte toplam hızı döner
        /// </summary>
        public float GetTotalSpeed()
        {
            return GetCalculatedStats().Speed;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam manevrayı döner
        /// </summary>
        public float GetTotalManeuverability()
        {
            return GetCalculatedStats().Maneuverability;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam top gücünü döner
        /// </summary>
        public float GetTotalCannonPower()
        {
            return GetCalculatedStats().CannonPower;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam kritik hasarını döner
        /// </summary>
        public float GetTotalCriticalHitDamage()
        {
            return GetCalculatedStats().CriticalHitDamage;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam yetenek gücünü döner
        /// </summary>
        public float GetTotalSkillPower()
        {
            return GetCalculatedStats().SkillPower;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam yetenek hızını döner
        /// </summary>
        public float GetTotalSkillCooldownReduction()
        {
            return GetCalculatedStats().SkillCooldownReduction;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam kaçınma şansını döner
        /// </summary>
        public float GetTotalDodgeChance()
        {
            return GetCalculatedStats().DodgeChance;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam şifa gücünü döner
        /// </summary>
        public float GetTotalHealingPower()
        {
            return GetCalculatedStats().HealingPower;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam şifa top gücünü döner
        /// </summary>
        public float GetTotalHealingCannonPower()
        {
            return GetCalculatedStats().HealingCannonPower;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam şifa isabet oranını döner
        /// </summary>
        public float GetTotalHealingHitRate()
        {
            return GetCalculatedStats().HealingHitRate;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam şifa kritik şansını döner
        /// </summary>
        public float GetTotalHealingCriticalChance()
        {
            return GetCalculatedStats().HealingCriticalChance;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam şifa kritik çarpanını döner
        /// </summary>
        public float GetTotalHealingCriticalMultiplier()
        {
            return GetCalculatedStats().HealingCriticalMultiplier;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam şifa menzilini döner
        /// </summary>
        public float GetTotalHealingRange()
        {
            return GetCalculatedStats().HealingRange;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam maksimum canı döner
        /// </summary>
        public int GetTotalMaxHull()
        {
            return GetCalculatedStats().MaxHull;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam maksimum manayı döner
        /// </summary>
        public int GetTotalMaxVigor()
        {
            return GetCalculatedStats().MaxVigor;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam ticaret kapasitesini döner
        /// </summary>
        public int GetTotalTradeCapacity()
        {
            return GetCalculatedStats().TradeCapacity;
        }

        /// <summary>
        /// Tayfa bonusları ile birlikte toplam keşif menzilini döner
        /// </summary>
        public float GetTotalExplorationRange()
        {
            return GetCalculatedStats().ExplorationRange;
        }

        /// <summary>
        /// Gülle bonusları ile birlikte toplam saldırı menzilini döner
        /// </summary>
        public float GetTotalRange()
        {
            var stats = GetCalculatedStats();
            return stats.Range + stats.CannonballRangeBonus;
        }

        /// <summary>
        /// Gülle bonusları ile birlikte toplam hit rate (doğruluk) döner
        /// </summary>
        public float GetTotalHitRate()
        {
            return GetCalculatedStats().FinalHitChance;
        }

        /// <summary>
        /// Gülle bonusları ile birlikte toplam kritik şansı döner
        /// </summary>
        public float GetTotalCriticalHitChance()
        {
            var stats = GetCalculatedStats();
            return Math.Min(15f, stats.CriticalHitChance + stats.CannonballCriticalBonus);
        }

        /// <summary>
        /// Gülle ile birlikte toplam hasarı hesaplar (AttackPower + CannonPower + Cannonball Damage)
        /// </summary>
        public float GetTotalDamageWithCannonball()
        {
            return GetCalculatedStats().TotalDamage;
        }

        /// <summary>
        /// İsabet kontrolü yapar (%80 default hit chance + bonuslar)
        /// </summary>
        public bool RollHitChance()
        {
            return GetCalculatedStats().RollHitChance();
        }

        /// <summary>
        /// Kritik vuruş kontrolü yapar
        /// </summary>
        public bool RollCriticalHit()
        {
            return GetCalculatedStats().RollCriticalHit();
        }

        /// <summary>
        /// Rastgele hasar hesaplar (±20% varyasyon)
        /// </summary>
        public float CalculateRandomDamage()
        {
            return GetCalculatedStats().CalculateRandomDamage();
        }

        /// <summary>
        /// Hasar aralığını getirir
        /// </summary>
        public (float Min, float Max) GetDamageRange()
        {
            return GetCalculatedStats().GetDamageRange();
        }

        #endregion

        /// <summary>
        /// Aktif tayfa üyelerinin listesini döner
        /// </summary>
        public IEnumerable<ShipCrew> GetActiveCrew()
        {
            return Crew?.Where(c => c.IsActive && c.CanWork()) ?? Enumerable.Empty<ShipCrew>();
        }

        /// <summary>
        /// Belirli roldeki tayfa üyelerini döner
        /// </summary>
        public IEnumerable<ShipCrew> GetCrewByRole(CrewRole role)
        {
            return Crew?.Where(c => c.Role == role && c.IsActive) ?? Enumerable.Empty<ShipCrew>();
        }

        /// <summary>
        /// Geminin toplam tayfa sayısını döner
        /// </summary>
        public int GetTotalCrewCount()
        {
            return Crew?.Count(c => c.IsActive) ?? 0;
        }

        /// <summary>
        /// Geminin çalışabilir tayfa sayısını döner
        /// </summary>
        public int GetWorkingCrewCount()
        {
            return Crew?.Count(c => c.IsActive && c.CanWork()) ?? 0;
        }

        /// <summary>
        /// Geminin ortalama tayfa etkinliğini hesaplar
        /// </summary>
        public float GetAverageCrewEfficiency()
        {
            var activeCrew = GetActiveCrew().ToList();
            if (!activeCrew.Any()) return 0f;

            return activeCrew.Average(c => c.CalculateEfficiency());
        }

        /// <summary>
        /// Ekipman değişikliği olduğunda tetiklenen event
        /// </summary>
        public event Action<Guid>? EquipmentChanged;

        /// <summary>
        /// Ekipman değiştirildiğinde cache'i invalidate etmek için kullanılır
        /// </summary>
        private void OnEquipmentChanged()
        {
            InvalidateStatsCache();
            EquipmentChanged?.Invoke(Id);
        }

        /// <summary>
        /// Tayfa değiştirildiğinde cache'i invalidate etmek için kullanılır
        /// </summary>
        private void OnCrewChanged()
        {
            InvalidateStatsCache();
        }

        /// <summary>
        /// Ekipman eşyası ekler
        /// </summary>
        public void EquipItem(EquipmentSlot equipmentSlot)
        {
            if (equipmentSlot == null) throw new ArgumentNullException(nameof(equipmentSlot));
            if (equipmentSlot.ShipId != Id) throw new ArgumentException("Equipment slot belongs to different ship");

            // Aynı slot tipindeki mevcut ekipmanı kaldır
            var existingSlot = Equipment.FirstOrDefault(e => e.SlotType == equipmentSlot.SlotType);
            if (existingSlot != null)
            {
                Equipment.Remove(existingSlot);
            }

            Equipment.Add(equipmentSlot);
            OnEquipmentChanged();
        }

        /// <summary>
        /// Ekipman eşyasını kaldırır
        /// </summary>
        public bool UnequipItem(EquipmentSlotType slotType)
        {
            var equipmentSlot = Equipment.FirstOrDefault(e => e.SlotType == slotType);
            if (equipmentSlot == null) return false;

            Equipment.Remove(equipmentSlot);
            OnEquipmentChanged();
            return true;
        }

        /// <summary>
        /// Tayfa üyesi ekler
        /// </summary>
        public void AddCrewMember(ShipCrew crewMember)
        {
            if (crewMember == null) throw new ArgumentNullException(nameof(crewMember));
            if (crewMember.ShipId != Id) throw new ArgumentException("Crew member belongs to different ship");

            Crew.Add(crewMember);
            OnCrewChanged();
        }

        /// <summary>
        /// Tayfa üyesini kaldırır
        /// </summary>
        public bool RemoveCrewMember(Guid crewMemberId)
        {
            var crewMember = Crew?.FirstOrDefault(c => c.Id == crewMemberId);
            if (crewMember == null) return false;

            crewMember.SetActive(false);
            OnCrewChanged();
            return true;
        }

        #endregion

        #region Gülle Yönetimi

        /// <summary>
        /// Geminin sahip olduğu tüm cannonball'ları getirir
        /// </summary>
        public IEnumerable<ShipCannonballInventory> GetAvailableCannonballs()
        {
            return CannonballInventory.Where(ci => 
                ci.Quantity > 0 && 
                ci.CannonballType != null && 
                ci.CannonballType.IsActive
            ).OrderByDescending(ci => ci.CannonballType!.BaseDamage); // Güçlü gülleler önce
        }

        /// <summary>
        /// Aktif olarak seçili cannonball'ı getirir
        /// </summary>
        public ShipCannonballInventory? GetActiveCannonball()
        {
            if (!ActiveCannonballTypeId.HasValue)
            {
                // Default olarak en güçlü gülle
                return GetAvailableCannonballs().FirstOrDefault();
            }

            return CannonballInventory.FirstOrDefault(ci => 
                ci.CannonballTypeId == ActiveCannonballTypeId.Value && 
                ci.Quantity > 0 && 
                ci.CannonballType != null && 
                ci.CannonballType.IsActive
            );
        }

        /// <summary>
        /// Cannonball tipini değiştirir
        /// </summary>
        public void SetActiveCannonball(int cannonballTypeId)
        {
            var cannonball = CannonballInventory.FirstOrDefault(ci => 
                ci.CannonballTypeId == cannonballTypeId && 
                ci.Quantity > 0
            );

            if (cannonball != null)
            {
                ActiveCannonballTypeId = cannonballTypeId;
                UpdatedAt = DateTime.UtcNow;
                
                // Sadece cannonball statlarını güncelle (performance optimization)
                if (_cachedStats != null)
                {
                    GetCalculatedStatsWithNewCannonball();
                }
            }
        }

        /// <summary>
        /// Gülle tüketir (ateş ettiğinde çağrılır)
        /// </summary>
        public bool ConsumeCannonball()
        {
            var activeCannonball = GetActiveCannonball();
            if (activeCannonball == null || activeCannonball.Quantity <= 0)
                return false;

            activeCannonball.ConsumeCannonballs(1);
            
            // Gülle biterse başka bir gülle seç
            if (activeCannonball.Quantity <= 0)
            {
                var nextCannonball = GetAvailableCannonballs().FirstOrDefault();
                ActiveCannonballTypeId = nextCannonball?.CannonballTypeId;
            }

            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Ateş edebilir mi kontrol eder (gülle var mı?)
        /// </summary>
        public bool CanFire()
        {
            var activeCannonball = GetActiveCannonball();
            return activeCannonball != null && activeCannonball.Quantity > 0;
        }

        /// <summary>
        /// Aktif güllenin özelliklerini getirir
        /// </summary>
        public CannonballType? GetActiveCannonballType()
        {
            var activeCannonball = GetActiveCannonball();
            return activeCannonball?.CannonballType;
        }

        /// <summary>
        /// Aktif güllenin hasar değerini getirir
        /// </summary>
        public int GetActiveCannonballDamage()
        {
            var activeCannonballType = GetActiveCannonballType();
            return activeCannonballType?.BaseDamage ?? 0;
        }

        /// <summary>
        /// Aktif güllenin menzil bonusunu getirir
        /// </summary>
        public float GetActiveCannonballRangeBonus()
        {
            var activeCannonballType = GetActiveCannonballType();
            return activeCannonballType?.RangeBonus ?? 0f;
        }

        /// <summary>
        /// Aktif güllenin toplam bonuslarını hesaplar
        /// </summary>
        public CannonballBonuses GetCannonballBonuses()
        {
            var activeCannonball = GetActiveCannonball();
            var activeCannonballType = activeCannonball?.CannonballType;
            
            if (activeCannonball == null || activeCannonballType == null)
                return new CannonballBonuses();

            return new CannonballBonuses
            {
                DamageBonus = activeCannonballType.BaseDamage,
                RangeBonus = activeCannonballType.RangeBonus,
                AccuracyBonus = activeCannonballType.AccuracyBonus,
                CriticalChanceBonus = activeCannonballType.CriticalChanceBonus,
                CannonballType = activeCannonballType.Name,
                RemainingCount = activeCannonball.Quantity
            };
        }

        /// <summary>
        /// Ship'e cannonball ekler
        /// </summary>
        public bool AddCannonballs(int cannonballTypeId, int quantity)
        {
            var existingInventory = CannonballInventory.FirstOrDefault(ci => ci.CannonballTypeId == cannonballTypeId);
            
            if (existingInventory != null)
            {
                // Varsa mevcut stoğa ekle
                var cannonballType = existingInventory.CannonballType;
                if (cannonballType == null) return false;
                
                return existingInventory.AddCannonballs(quantity, cannonballType.MaxStackSize);
            }
            else
            {
                // Yoksa yeni inventory oluştur
                var newInventory = new ShipCannonballInventory(Id, cannonballTypeId, quantity);
                CannonballInventory.Add(newInventory);
                UpdatedAt = DateTime.UtcNow;
                return true;
            }
        }

        /// <summary>
        /// Cannonball tipini siler (quantity = 0 yapar)
        /// </summary>
        public void RemoveCannonballs(int cannonballTypeId)
        {
            var inventory = CannonballInventory.FirstOrDefault(ci => ci.CannonballTypeId == cannonballTypeId);
            if (inventory != null)
            {
                inventory.SetQuantity(0, int.MaxValue);
                
                // Aktif gülle buysa başka birini seç
                if (ActiveCannonballTypeId == cannonballTypeId)
                {
                    var nextCannonball = GetAvailableCannonballs().FirstOrDefault();
                    ActiveCannonballTypeId = nextCannonball?.CannonballTypeId;
                }
                
                UpdatedAt = DateTime.UtcNow;
            }
        }

        #endregion

        #region Diğer Metotlar

        private void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Geminin altınını artırır (public method)
        /// </summary>
        public void AddGoldToShip(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Geminin altınını azaltır (public method)
        /// </summary>
        public bool TrySpendGold(int amount)
        {
            if (amount <= 0 || Gold < amount) return false;
            Gold -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Geminin altın miktarını direkt set eder (public method)
        /// </summary>
        public void SetGold(int amount)
        {
            if (amount < 0) return;
            Gold = amount;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion
    }
}