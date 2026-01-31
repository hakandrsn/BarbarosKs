using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Kullanıcı kimliğini, güvenliğini ve oyun dışı verileri yöneten temel varlık.
    /// Bu varlık, kendi iş kurallarını kendi metotları içinde barındırır (DDD Prensibi).
    /// </summary>
    public partial class Account
    {
        // EF Core'un veritabanından okuma yaparken kullanması için private constructor.
        private Account() { }

        /// <summary>
        /// Yeni bir hesap oluşturur.
        /// </summary>
        /// <param name="email">Geçerli bir e-posta adresi.</param>
        /// <param name="passwordHash">Hash'lenmiş kullanıcı şifresi.</param>
        public Account(string email, string passwordHash)
        {
            if (!IsValidEmail(email))
                throw new ArgumentException("Geçersiz bir email adresi.", nameof(email));
            if (string.IsNullOrWhiteSpace(passwordHash))
                throw new ArgumentNullException(nameof(passwordHash));

            Email = email;
            PasswordHash = passwordHash;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        [Key]
        public Guid Id { get; private set; } = Guid.NewGuid();

        [Required, EmailAddress, MaxLength(100)]
        public string Email { get; private set; } = null!;

        [Required]
        public string PasswordHash { get; private set; } = null!;

        public bool IsEmailVerified { get; private set; }
        public DateTime LastLoginDate { get; private set; }
        public bool IsLocked { get; private set; }
        public int FailedLoginAttempts { get; private set; }
        public DateTime? LockoutEndDate { get; private set; }

        public bool IsBanned { get; private set; }
        public string? BanReason { get; private set; }
        public int Pearls { get; private set; } // Account-wide Premium Currency

        public string? VerificationToken { get; private set; }
        public DateTime? VerificationTokenExpiry { get; private set; }
        public string? ResetPasswordToken { get; private set; }
        public DateTime? ResetPasswordTokenExpiry { get; private set; }

        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        // --- İlişkiler ---
        public Guid? PlayerId { get; private set; }
        public Player? Player { get; private set; }

        public ICollection<Role> Roles { get; private set; } = new List<Role>();
        public ICollection<AccountLoginHistory> LoginHistory { get; private set; } = new List<AccountLoginHistory>();


        // --- Entity Metotları (İş Mantığı) ---

        /// <summary>
        /// Bu hesaba bir oyuncu karakteri atar. Sadece bir kez yapılabilir.
        /// </summary>
        public void SetPlayer(Player player)
        {
            if (Player != null) throw new InvalidOperationException("Bu hesaba zaten bir oyuncu bağlı.");
            Player = player ?? throw new ArgumentNullException(nameof(player));
            PlayerId = player.Id;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateLastLoginDate()
        {
            LastLoginDate = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Başarılı veya başarısız bir giriş denemesini kaydeder ve ilgili durumları günceller.
        /// </summary>
        public void RecordLogin(string ipAddress, string userAgent, bool successful)
        {
            if (successful)
            {
                LastLoginDate = DateTime.UtcNow;
                FailedLoginAttempts = 0;
                IsLocked = false;
                LockoutEndDate = null;
            }
            else
            {
                FailedLoginAttempts++;
                // 5 başarısız girişimden sonra hesabı 30 dakikalığına kilitle
                if (FailedLoginAttempts >= 5)
                {
                    IsLocked = true;
                    LockoutEndDate = DateTime.UtcNow.AddMinutes(30);
                }
            }

            LoginHistory.Add(new AccountLoginHistory(Id, ipAddress, userAgent, successful));
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// E-posta doğrulaması için yeni bir token oluşturur ve son kullanma tarihini ayarlar.
        /// </summary>
        public void GenerateEmailVerificationToken()
        {
            VerificationToken = Guid.NewGuid().ToString("N");
            VerificationTokenExpiry = DateTime.UtcNow.AddDays(1); // 1 gün geçerli
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Gelen token'ı kontrol ederek e-posta adresini doğrular.
        /// </summary>
        public void VerifyEmail(string token)
        {
            if (IsEmailVerified) return;
            if (string.IsNullOrEmpty(VerificationToken) || VerificationToken != token)
                throw new InvalidOperationException("Geçersiz doğrulama kodu.");
            if (VerificationTokenExpiry.HasValue && VerificationTokenExpiry.Value < DateTime.UtcNow)
                throw new InvalidOperationException("Doğrulama kodunun süresi dolmuş.");

            IsEmailVerified = true;
            VerificationToken = null;
            VerificationTokenExpiry = null;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Şifre sıfırlama için yeni bir token oluşturur ve son kullanma tarihini ayarlar.
        /// </summary>
        public void GeneratePasswordResetToken()
        {
            ResetPasswordToken = Guid.NewGuid().ToString("N");
            ResetPasswordTokenExpiry = DateTime.UtcNow.AddHours(1); // 1 saat geçerli
            UpdatedAt = DateTime.UtcNow;
        }
        
        /// <summary>
        /// Gelen token'ı ve yeni şifreyi kullanarak şifreyi günceller.
        /// </summary>
        public void ResetPassword(string token, string newPasswordHash)
        {
            if (string.IsNullOrEmpty(ResetPasswordToken) || ResetPasswordToken != token)
                throw new InvalidOperationException("Geçersiz şifre sıfırlama kodu.");
            if (ResetPasswordTokenExpiry.HasValue && ResetPasswordTokenExpiry.Value < DateTime.UtcNow)
                throw new InvalidOperationException("Şifre sıfırlama kodunun süresi dolmuş.");
            if (string.IsNullOrWhiteSpace(newPasswordHash))
                throw new ArgumentNullException(nameof(newPasswordHash));

            PasswordHash = newPasswordHash;
            ResetPasswordToken = null;
            ResetPasswordTokenExpiry = null;
            ResetPasswordTokenExpiry = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Ban(string reason)
        {
            IsBanned = true;
            BanReason = reason;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Unban()
        {
            IsBanned = false;
            BanReason = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void AddPearls(int amount)
        {
            if (amount < 0) throw new ArgumentException("Amount must be positive");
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
        
        private static bool IsValidEmail(string email)
        {
            return !string.IsNullOrWhiteSpace(email) && MyRegex().IsMatch(email);
        }

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase, "en-TR")]
        private static partial Regex MyRegex();
    }

    /// <summary>
    /// Her bir giriş denemesini kaydeden yardımcı varlık.
    /// </summary>
    public class AccountLoginHistory
    {
        private AccountLoginHistory() { } // EF Core için

        public AccountLoginHistory(Guid accountId, string ipAddress, string userAgent, bool isSuccessful)
        {
            AccountId = accountId;
            IpAddress = ipAddress;
            UserAgent = userAgent;
            IsSuccessful = isSuccessful;
            LoginTime = DateTime.UtcNow;
        }
        
        [Key] public Guid Id { get; private set; } = Guid.NewGuid();
        [Required] public Guid AccountId { get; private set; }
        [ForeignKey(nameof(AccountId))] public Account Account { get; private set; } = null!;
        [Required] public DateTime LoginTime { get; private set; }
        [Required, MaxLength(50)] public string IpAddress { get; private set; }
        [MaxLength(500)] public string UserAgent { get; private set; }
        public bool IsSuccessful { get; private set; }
    }
}