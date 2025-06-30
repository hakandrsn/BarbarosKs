using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;
using BarbarosKs.core.Enums;
using BarbarosKs.Domain.Enums; // FriendshipStatus gibi enum'lar için

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Oyuncunun oyun içindeki kimliğini, sosyal ilişkilerini ve sahip olduğu varlıkları (gemiler, hesap geneli para birimleri) yönetir.
    /// Oyun ilerlemesi (level, xp, zafer) gibi istatistikler Ship entity'sinde tutulur.
    /// </summary>
    public partial class Player
    {
        public const int MaxShipsAllowed = 4;

        private Player()
        {
        } // EF Core için

        public Player(string username, Guid accountId, Account newAccount)
        {
            if (!IsValidUsername(username))
                throw new ArgumentException("Kullanıcı adı geçersiz.", nameof(username));

            Username = username;
            AccountId = accountId;
            Account = newAccount;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
            LastActivity = DateTime.UtcNow;
        }

        #endregion

        #region Özellikler

        [Key] public Guid Id { get; private set; } = Guid.NewGuid();

        [Required, MaxLength(50), MinLength(5)]
        public string Username { get; private set; }

        [MaxLength(255)] public string? AvatarUrl { get; private set; }
        [MaxLength(100)] public string? StatusMessage { get; private set; }

        #region Para Birimleri

        public int Pearls { get; private set; } = 100; // Premium para birimi
        public int Artifacts { get; private set; } = 0; // Nadir para birimi

        #endregion

        #region Oyuncu Durumu

        public bool IsOnline { get; private set; }
        public DateTime LastActivity { get; private set; }

        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        #endregion

        #region İlişkiler

        [Required] public Guid AccountId { get; private set; }
        public Account Account { get; private set; } = null!;

        public ICollection<Ship> Ships { get; private set; } = new List<Ship>();

        public Guid? ActiveShipId { get; private set; }
        [ForeignKey(nameof(ActiveShipId))] public Ship? ActiveShip { get; private set; }

        #endregion

        #region SOSYAL İLİŞKİLER (ALTYAPI)

        #region İlişkiler

        // Bu koleksiyonlar veritabanında tabloların oluşmasını sağlar.
        // Metotları ileride implemente edeceğiz.
        public ICollection<PlayerFriend> Friends { get; private set; } = new List<PlayerFriend>();
        public ICollection<PlayerMessage> SentMessages { get; private set; } = new List<PlayerMessage>();
        public ICollection<PlayerMessage> ReceivedMessages { get; private set; } = new List<PlayerMessage>();

        #endregion

        #region METOTLAR (İŞ MANTIKLARI)

        #region Profil Yönetimi

        public void UpdateUsername(string newUsername)
        {
            if (!IsValidUsername(newUsername))
                throw new ArgumentException("Geçersiz kullanıcı adı.", nameof(newUsername));
            Username = newUsername;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateAvatar(string? avatarUrl)
        {
            AvatarUrl = avatarUrl;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateStatusMessage(string? statusMessage)
        {
            if (statusMessage?.Length > 100)
                throw new ArgumentException("Durum mesajı 100 karakteri aşamaz.", nameof(statusMessage));
            StatusMessage = statusMessage;
            UpdatedAt = DateTime.UtcNow;
        }

        public void SetOnlineStatus(bool isOnline)
        {
            IsOnline = isOnline;
            LastActivity = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Para Yönetimi

        public void AddPearls(int amount)
        {
            if (amount <= 0) throw new ArgumentException("Miktar pozitif olmalı.", nameof(amount));
            Pearls += amount;
            UpdatedAt = DateTime.UtcNow;
        }

        public bool TrySpendPearls(int amount)
        {
            if (amount <= 0 || Pearls < amount) return false;
            Pearls -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public void AddArtifacts(int amount)
        {
            if (amount <= 0) throw new ArgumentException("Miktar pozitif olmalı.", nameof(amount));
            Artifacts += amount;
            UpdatedAt = DateTime.UtcNow;
        }

        public bool TrySpendArtifacts(int amount)
        {
            if (amount <= 0 || Artifacts < amount) return false;
            Artifacts -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        #endregion

        #region Gemi Yönetimi

        /// <summary>
        /// Oyuncuya yeni bir gemi ekler.
        /// </summary>
        /// <param name="name">Geminin adı.</param>
        /// <param name="type">Geminin tipi (örn: "Sloop", "Galleon"). Bu tip, geminin başlangıç statlarını belirler.</param>
        /// <returns>Oluşturulan yeni Ship nesnesi.</returns>
        public Ship AddShip(string name, ShipType type)
        {
            if (Ships.Count >= MaxShipsAllowed)
                throw new InvalidOperationException($"En fazla {MaxShipsAllowed} gemiye sahip olunabilir.");

            var newShip = new Ship(name, type, this.Id);
            Ships.Add(newShip);

            UpdatedAt = DateTime.UtcNow;
            return newShip;
        }

        /// <summary>
        /// Oyuncunun filosundan bir gemiyi kaldırır.
        /// </summary>
        public void RemoveShip(Guid shipId)
        {
            var shipToRemove = Ships.FirstOrDefault(s => s.Id == shipId);
            if (shipToRemove == null)
                throw new InvalidOperationException("Oyuncu bu gemiye sahip değil.");

            // Eğer silinen gemi aktif gemi ise, aktif gemi seçimini kaldır.
            if (ActiveShipId == shipId)
            {
                ActiveShipId = null;
                ActiveShip = null;
            }

            Ships.Remove(shipToRemove);
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Belirtilen gemiyi oyuncunun aktif gemisi olarak ayarlar.
        /// </summary>
        public void SetActiveShip(Guid shipId)
        {
            var shipToActivate = Ships.FirstOrDefault(s => s.Id == shipId);
            if (shipToActivate == null)
                throw new InvalidOperationException("Oyuncu bu gemiye sahip değil veya gemi ID'si geçersiz.");

            // Önce mevcut aktif olan geminin IsActive bayrağını false yap (varsa).
            ActiveShip?.Deactivate();

            // Yeni gemiyi aktif et.
            shipToActivate.Activate();
            ActiveShipId = shipToActivate.Id;
            ActiveShip = shipToActivate; // Navigation property'yi de güncellemek önemlidir.
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        private static bool IsValidUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Length < 5 || username.Length > 30) return false;
            return MyRegex().IsMatch(username);
        }

        [GeneratedRegex(@"^[a-zA-Z0-9_-]+$")]
        private static partial Regex MyRegex();
    }

    // MaxShips attribute'u burada veya ayrı bir dosyada olabilir.
}