using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace BarbarosKs.Domain.Entities;

public class Account
{
    private Account()
    {
    } // EF Core için boş constructor

    public Account(string email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentNullException(nameof(email), "Email boş olamaz.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentNullException(nameof(passwordHash), "Şifre hash'i boş olamaz.");

        if (!IsValidEmail(email))
            throw new ArgumentException("Geçerli bir email adresi giriniz.", nameof(email));

        Email = email;
        PasswordHash = passwordHash;
    }

    [Key] public Guid Id { get; } = Guid.NewGuid();

    [Required]
    [EmailAddress]
    [MaxLength(100)]
    public string Email { get; private set; }

    [Required] public string PasswordHash { get; private set; }

    // TokenService için property alias
    public string Password => PasswordHash;

    public bool IsEmailVerified { get; private set; }
    public DateTime LastLoginDate { get; private set; } = DateTime.UtcNow;
    public bool IsLocked { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockoutEndDate { get; private set; }
    public string? VerificationToken { get; private set; }
    public DateTime? VerificationTokenExpiry { get; private set; }
    public string? ResetPasswordToken { get; private set; }
    public DateTime? ResetPasswordTokenExpiry { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    // İlişkiler
    public Guid? PlayerId { get; private set; }
    public Player Player { get; private set; } // Bire-bir ilişki
    public ICollection<Role> Roles { get; } = new List<Role>(); // Çoka-çok ilişki
    public ICollection<AccountLoginHistory> LoginHistory { get; } = new List<AccountLoginHistory>();

    // Hesap metodları
    public void SetPlayer(Player player)
    {
        if (Player != null)
            throw new InvalidOperationException("Bu hesaba zaten bir oyuncu bağlı.");

        Player = player ?? throw new ArgumentNullException(nameof(player));
        PlayerId = player.Id;
        UpdatedAt = DateTime.UtcNow;
    }

    public void VerifyEmail(string token)
    {
        if (IsEmailVerified)
            return;

        if (string.IsNullOrEmpty(VerificationToken) || VerificationToken != token)
            throw new InvalidOperationException("Geçersiz doğrulama kodu.");

        if (VerificationTokenExpiry.HasValue && VerificationTokenExpiry.Value < DateTime.UtcNow)
            throw new InvalidOperationException("Doğrulama kodunun süresi dolmuş.");

        IsEmailVerified = true;
        VerificationToken = null;
        VerificationTokenExpiry = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void GenerateEmailVerificationToken()
    {
        VerificationToken = Guid.NewGuid().ToString("N");
        VerificationTokenExpiry = DateTime.UtcNow.AddDays(1);
        UpdatedAt = DateTime.UtcNow;
    }

    public void GeneratePasswordResetToken()
    {
        ResetPasswordToken = Guid.NewGuid().ToString("N");
        ResetPasswordTokenExpiry = DateTime.UtcNow.AddHours(1);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ResetPassword(string token, string newPasswordHash)
    {
        if (string.IsNullOrEmpty(ResetPasswordToken) || ResetPasswordToken != token)
            throw new InvalidOperationException("Geçersiz şifre sıfırlama kodu.");

        if (ResetPasswordTokenExpiry.HasValue && ResetPasswordTokenExpiry.Value < DateTime.UtcNow)
            throw new InvalidOperationException("Şifre sıfırlama kodunun süresi dolmuş.");

        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentNullException(nameof(newPasswordHash), "Yeni şifre hash'i boş olamaz.");

        PasswordHash = newPasswordHash;
        ResetPasswordToken = null;
        ResetPasswordTokenExpiry = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeEmail(string newEmail)
    {
        if (string.IsNullOrWhiteSpace(newEmail))
            throw new ArgumentNullException(nameof(newEmail), "Email boş olamaz.");

        if (!IsValidEmail(newEmail))
            throw new ArgumentException("Geçerli bir email adresi giriniz.", nameof(newEmail));

        Email = newEmail;
        IsEmailVerified = false; // Yeni email doğrulanmalı
        GenerateEmailVerificationToken();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentNullException(nameof(newPasswordHash), "Yeni şifre hash'i boş olamaz.");

        PasswordHash = newPasswordHash;
        UpdatedAt = DateTime.UtcNow;
    }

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

            // 5 başarısız girişimden sonra hesabı kilitle
            if (FailedLoginAttempts >= 5)
            {
                IsLocked = true;
                LockoutEndDate = DateTime.UtcNow.AddMinutes(30); // 30 dakika kilitle
            }
        }

        var loginRecord = new AccountLoginHistory
        {
            AccountId = Id,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            IsSuccessful = successful,
            LoginTime = DateTime.UtcNow
        };

        LoginHistory.Add(loginRecord);
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddRole(Role role)
    {
        if (role == null)
            throw new ArgumentNullException(nameof(role));

        if (!Roles.Any(r => r.Id == role.Id))
        {
            Roles.Add(role);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void UpdateLastLoginDate()
    {
        LastLoginDate = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;   
    }

    public void RemoveRole(Role role)
    {
        if (role == null)
            throw new ArgumentNullException(nameof(role));

        var existingRole = Roles.FirstOrDefault(r => r.Id == role.Id);
        if (existingRole != null)
        {
            Roles.Remove(existingRole);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            // RFC 5322 email regex
            var regex = new Regex(
                @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$");
            return regex.IsMatch(email);
        }
        catch
        {
            return false;
        }
    }
}

// Giriş geçmişi için yardımcı sınıf
public class AccountLoginHistory
{
    [Key] public Guid Id { get; set; } = Guid.NewGuid();

    [Required] public Guid AccountId { get; set; }

    [ForeignKey(nameof(AccountId))] public Account Account { get; set; }

    [Required] public DateTime LoginTime { get; set; }

    [Required] [MaxLength(50)] public string IpAddress { get; set; }

    [MaxLength(500)] public string UserAgent { get; set; }

    public bool IsSuccessful { get; set; }
}