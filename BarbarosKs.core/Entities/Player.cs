using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;
using BarbarosKs.core.Enums;

namespace BarbarosKs.core.Entities;

public class Player
{
    private Player() { } // EF Core için boş constructor

    public Player(string username, Guid accountId, Account account)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentNullException(nameof(username), "Kullanıcı adı boş olamaz.");

        if (!IsValidUsername(username))
            throw new ArgumentException("Kullanıcı adı geçersiz. 5-50 karakter uzunluğunda ve sadece harf, rakam, alt çizgi ve tire içerebilir.", nameof(username));

        Username = username;
        AccountId = accountId;
        Account = account ?? throw new ArgumentNullException(nameof(account));
        LastActivity = DateTime.UtcNow;
    }

    [Key] 
    public Guid Id { get; private set; } = Guid.NewGuid();

    [Required] 
    [MaxLength(50)] 
    [MinLength(5)] 
    public string Username { get; private set; }

    [MaxLength(255)] 
    public string? AvatarUrl { get; private set; }

    // Level ve Deneyim Puanı
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; } = 0;
    public int RequiredExperienceForNextLevel => (int)(Level * 1000 * 1.2); // Seviye başına 1000 XP gereksinimi

    // Para Birimleri (Hesaba ait olanlar)
    public int Pearls { get; private set; } = 100; // Premium para birimi
    public int Artifacts { get; private set; } = 0;  // Nadir para birimi

    // İstatistikler
    public int Victories { get; private set; } = 0;
    public int Defeats { get; private set; } = 0;
    public int TotalBattles => Victories + Defeats;
    public float WinRatio => TotalBattles == 0 ? 0 : (float)Victories / TotalBattles;
    public int TotalDamageDealt { get; private set; } = 0;
    public int TotalGoldEarned { get; private set; } = 0;
    public int QuestsCompleted { get; private set; } = 0;

    // Oyuncu durumu
    public bool IsOnline { get; private set; } = false;
    public DateTime LastActivity { get; private set; } = DateTime.UtcNow;
    public string? LastKnownLocation { get; private set; } // Son bilinen konum (harita koordinatları veya bölge adı)
    public bool IsBanned { get; private set; } = false;
    public DateTime? BanExpiryDate { get; private set; }
    public string? BanReason { get; private set; }

    // Sosyal özellikler
    public bool IsLookingForCrew { get; private set; } = false; // Mürettebat/klan/lonca arıyor mu
    public string? StatusMessage { get; private set; } // Durum mesajı

    // Oluşturma ve güncelleme tarihleri
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    // İlişkiler
    [Required] 
    public Guid AccountId { get; private set; } // Foreign Key

    [ForeignKey(nameof(AccountId))] 
    public Account Account { get; private set; }

    [MaxShips(4)]
    public ICollection<Ship> Ships { get; private set; } = new List<Ship>();

    public Guid? ActiveShipId { get; private set; } // Aktif olarak kullanılan gemi

    [ForeignKey(nameof(ActiveShipId))]
    public Ship? ActiveShip { get; private set; }

    public ICollection<PlayerAchievement> Achievements { get; private set; } = new List<PlayerAchievement>();
    public ICollection<PlayerFriend> Friends { get; private set; } = new List<PlayerFriend>();
    public ICollection<PlayerMessage> SentMessages { get; private set; } = new List<PlayerMessage>();
    public ICollection<PlayerMessage> ReceivedMessages { get; private set; } = new List<PlayerMessage>();

    // Gemi yönetimi metodları
    public const int MaxShipsAllowed = 4;

    public bool CanAddShip()
    {
        return Ships.Count < MaxShipsAllowed;
    }

    public Ship AddShip(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentNullException(nameof(name), "Gemi adı boş olamaz.");

        if (!CanAddShip())
            throw new InvalidOperationException($"Bir oyuncu en fazla {MaxShipsAllowed} gemiye sahip olabilir.");

        var ship = new Ship(name, Id);
        Ships.Add(ship);

        // İlk gemi ise aktif gemi olarak ayarla
        if (Ships.Count == 1)
        {
            SetActiveShip(ship);
        }

        UpdatedAt = DateTime.UtcNow;
        return ship;
    }

    public void RemoveShip(Ship ship)
    {
        if (ship == null)
            throw new ArgumentNullException(nameof(ship));

        if (!Ships.Contains(ship))
            throw new InvalidOperationException("Bu gemi oyuncuya ait değil.");

        // Aktif gemi siliniyorsa, aktif gemiyi null yap
        if (ActiveShipId == ship.Id)
        {
            ActiveShipId = null;
            ActiveShip = null;
        }

        Ships.Remove(ship);
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetActiveShip(Ship ship)
    {
        if (ship == null)
            throw new ArgumentNullException(nameof(ship));

        if (!Ships.Contains(ship))
            throw new InvalidOperationException("Bu gemi oyuncuya ait değil.");

        ActiveShipId = ship.Id;
        ActiveShip = ship;
        UpdatedAt = DateTime.UtcNow;
    }

    // Profil yönetimi metodları
    public void UpdateUsername(string newUsername)
    {
        if (string.IsNullOrWhiteSpace(newUsername))
            throw new ArgumentNullException(nameof(newUsername), "Kullanıcı adı boş olamaz.");

        if (!IsValidUsername(newUsername))
            throw new ArgumentException("Kullanıcı adı geçersiz. 5-50 karakter uzunluğunda ve sadece harf, rakam, alt çizgi ve tire içerebilir.", nameof(newUsername));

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
            throw new ArgumentException("Durum mesajı 100 karakterden uzun olamaz.", nameof(statusMessage));

        StatusMessage = statusMessage;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetLookingForCrew(bool isLooking)
    {
        IsLookingForCrew = isLooking;
        UpdatedAt = DateTime.UtcNow;
    }

    // Para yönetimi metodları
    public void AddPearls(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(amount));

        Pearls += amount;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool TrySpendPearls(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(amount));

        if (Pearls < amount)
            return false;

        Pearls -= amount;
        UpdatedAt = DateTime.UtcNow;
        return true;
    }

    public void AddArtifacts(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(amount));

        Artifacts += amount;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool TrySpendArtifacts(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(amount));

        if (Artifacts < amount)
            return false;

        Artifacts -= amount;
        UpdatedAt = DateTime.UtcNow;
        return true;
    }

    // Oyun ilerleme metodları
    public void AddExperience(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Miktar sıfırdan büyük olmalıdır.", nameof(amount));

        Experience += amount;

        // Seviye atlama kontrolü
        while (Experience >= RequiredExperienceForNextLevel)
        {
            Level++;
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordVictory(int damageDealt, int goldEarned)
    {
        Victories++;
        TotalDamageDealt += damageDealt;
        TotalGoldEarned += goldEarned;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordDefeat(int damageDealt)
    {
        Defeats++;
        TotalDamageDealt += damageDealt;
        UpdatedAt = DateTime.UtcNow;
    }

    public void CompleteQuest(int experienceReward, int pearlsReward = 0, int artifactsReward = 0)
    {
        QuestsCompleted++;
        AddExperience(experienceReward);

        if (pearlsReward > 0)
            AddPearls(pearlsReward);

        if (artifactsReward > 0)
            AddArtifacts(artifactsReward);

        UpdatedAt = DateTime.UtcNow;
    }

    // Oyuncu durumu metodları
    public void SetOnlineStatus(bool isOnline)
    {
        IsOnline = isOnline;
        LastActivity = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateLocation(string location)
    {
        if (string.IsNullOrWhiteSpace(location))
            throw new ArgumentNullException(nameof(location), "Konum boş olamaz.");

        LastKnownLocation = location;
        LastActivity = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Ban(string reason, TimeSpan duration)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentNullException(nameof(reason), "Yasaklama nedeni boş olamaz.");

        IsBanned = true;
        BanReason = reason;
        BanExpiryDate = DateTime.UtcNow.Add(duration);
        IsOnline = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Unban()
    {
        IsBanned = false;
        BanReason = null;
        BanExpiryDate = null;
        UpdatedAt = DateTime.UtcNow;
    }

    // Arkadaşlık yönetimi
    public void AddFriend(Player friend, bool isMutual = false)
    {
        if (friend == null)
            throw new ArgumentNullException(nameof(friend));

        if (friend.Id == Id)
            throw new InvalidOperationException("Oyuncu kendisiyle arkadaş olamaz.");

        if (Friends.Any(f => f.FriendId == friend.Id))
            return; // Zaten arkadaş

        var friendship = new PlayerFriend
        {
            PlayerId = Id,
            Player = this,
            FriendId = friend.Id,
            Friend = friend,
            CreatedAt = DateTime.UtcNow,
            Status = isMutual ? FriendshipStatus.Accepted : FriendshipStatus.Pending
        };

        Friends.Add(friendship);

        // Karşılıklı arkadaşlık ise
        if (isMutual)
        {
            var reverseFriendship = new PlayerFriend
            {
                PlayerId = friend.Id,
                Player = friend,
                FriendId = Id,
                Friend = this,
                CreatedAt = DateTime.UtcNow,
                Status = FriendshipStatus.Accepted
            };

            friend.Friends.Add(reverseFriendship);
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveFriend(Guid friendId)
    {
        var friendship = Friends.FirstOrDefault(f => f.FriendId == friendId);
        if (friendship != null)
        {
            Friends.Remove(friendship);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void AcceptFriendRequest(Guid friendId)
    {
        var friendship = Friends.FirstOrDefault(f => f.FriendId == friendId && f.Status == FriendshipStatus.Pending);
        if (friendship == null) return;
        friendship.Status = FriendshipStatus.Accepted;
        friendship.AcceptedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    // Mesajlaşma
    public PlayerMessage SendMessage(Player recipient, string content)
    {
        if (recipient == null)
            throw new ArgumentNullException(nameof(recipient));

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentNullException(nameof(content), "Mesaj içeriği boş olamaz.");

        if (IsBanned)
            throw new InvalidOperationException("Yasaklı oyuncular mesaj gönderemez.");

        var message = new PlayerMessage
        {
            SenderId = Id,
            Sender = this,
            RecipientId = recipient.Id,
            Recipient = recipient,
            Content = content,
            SentAt = DateTime.UtcNow
        };

        SentMessages.Add(message);
        recipient.ReceivedMessages.Add(message);

        UpdatedAt = DateTime.UtcNow;
        return message;
    }

    // Başarı yönetimi
    public void UnlockAchievement(Achievement achievement)
    {
        if (achievement == null)
            throw new ArgumentNullException(nameof(achievement));

        if (Achievements.Any(a => a.AchievementId == achievement.Id))
            return; // Zaten açılmış

        var playerAchievement = new PlayerAchievement
        {
            PlayerId = Id,
            AchievementId = achievement.Id,
            Achievement = achievement,
            UnlockedAt = DateTime.UtcNow
        };

        Achievements.Add(playerAchievement);

        // Başarı ödülleri
        if (achievement.ExperienceReward > 0)
            AddExperience(achievement.ExperienceReward);

        if (achievement.PearlsReward > 0)
            AddPearls(achievement.PearlsReward);

        if (achievement.ArtifactsReward > 0)
            AddArtifacts(achievement.ArtifactsReward);

        UpdatedAt = DateTime.UtcNow;
    }

    private static bool IsValidUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length < 5 || username.Length > 50)
            return false;

        // Sadece harf, rakam, alt çizgi ve tire içerebilir
        return Regex.IsMatch(username, @"^[a-zA-Z0-9_-]+$");
    }
}

public class MaxShipsAttribute : ValidationAttribute
{
    private readonly int _maxShips;

    public MaxShipsAttribute(int maxShips)
    {
        _maxShips = maxShips;
        ErrorMessage = $"Bir oyuncu en fazla {maxShips} gemiye sahip olabilir.";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is ICollection<Ship> ships && ships.Count > _maxShips)
        {
            return new ValidationResult(ErrorMessage);
        }

        return ValidationResult.Success;
    }
}
