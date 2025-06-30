using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Numerics;
using BarbarosKs.Domain.Enums;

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

        public Ship(string name, ShipType type, Guid playerId)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            if (string.IsNullOrWhiteSpace(type.ToString())) throw new ArgumentNullException(nameof(type));

            Name = name;
            Type = type;
            PlayerId = playerId;

            // Gemi tipine göre başlangıç statlarını ve can/vigor değerlerini ata
            InitializeStatsByType(type);
            CurrentHull = MaxHull;
            CurrentVigor = MaxVigor;

            // Başlangıç pozisyonunu ve rotasyonunu ayarla
            Position = Vector3.Zero;
            Rotation = Quaternion.Identity;

            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;

            IsActive = true;
            IsDocked = true;
            IsInCombat = false;
        }

        [Key] public Guid Id { get; private set; } = Guid.NewGuid();
        [Required, MaxLength(100)] public string Name { get; private set; }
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
        public int MaxHull { get; private set; }
        public int CurrentVigor { get; private set; } // Yetenek Enerjisi (Mana)
        public int MaxVigor { get; private set; }

        // --- İLERLEME (PROGRESSION) ---
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; } = 0;
        public int RequiredExperienceForNextLevel => (int)(Level * 1000 * 1.25);

        // --- GEMİYE ÖZEL PARA BİRİMİ ---
        public int Gold { get; private set; } = 5000;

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
        public string? ActiveCannonballType { get; private set; } // Aktif olarak seçili gülle tipi (ItemId gibi)

        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        // --- İLİŞKİLER ---
        [Required] public Guid PlayerId { get; private set; }
        [ForeignKey(nameof(PlayerId))] public Player Player { get; private set; } = null!;
        public ICollection<EquipmentSlot> Equipment { get; private set; } = new List<EquipmentSlot>();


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

            ActiveCannonballType = cannonballItemType;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Aktif olan gülleden bir adet kullanır ve ambardan eksiltir.
        /// </summary>
        public bool TryFireCannonball()
        {
            if (string.IsNullOrEmpty(ActiveCannonballType)) return false;

            // İlgili gülle item'ını ambarda bul ve miktarını azalt.
            // if(TryRemoveFromHold(activeCannonballItemId, 1)) { ... }

            return true;
        }

        #endregion

        /// <summary>
        /// Gemi tipine ve seviyesine göre temel statları (can, vigor, kargo vb.) ayarlar.
        /// Bu metot, gemi ilk oluşturulduğunda ve seviye atladığında çağrılır.
        /// </summary>
        private void InitializeStatsByType(ShipType shipType)
        {
            // Gemi tipine göre başlangıç değerlerini ve seviye başına artışları belirle
            switch (shipType)
            {
                case ShipType.Aziz: // Ticaret ustası
                    MaxHull = 500 + (Level * 25);
                    MaxVigor = 80 + (Level * 5);
                    MaxHoldWeight = 50 + (Level * 10);
                    break;
                case ShipType.Bazengineer: // Yavaş ve hantal ama dayanıklı ve güçlü
                    MaxHull = 1200 + (Level * 60);
                    MaxVigor = 120 + (Level * 10);
                    MaxHoldWeight = 200 + (Level * 20);
                    break;
                case ShipType.Gonzales:
                    MaxHull = 900 + (Level * 40);
                    MaxVigor = 160 + (Level * 15);
                    MaxHoldWeight = 70 + (Level * 10);
                    break;
                case ShipType.Marta:
                    MaxHull = 900 + (Level * 40);
                    MaxVigor = 160 + (Level * 15);
                    MaxHoldWeight = 70 + (Level * 10);
                    break;
                case ShipType.Zoro:
                    MaxHull = 900 + (Level * 40);
                    MaxVigor = 160 + (Level * 15);
                    MaxHoldWeight = 70 + (Level * 10);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(shipType), shipType, null);
            }

            UpdatedAt = DateTime.UtcNow;
        }

        private void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
        }
    }
}