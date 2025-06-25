using BarbarosKs.core.Entities;
using BarbarosKs.core.Services;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly GameDbContext _context;

    public AuthService(GameDbContext context)
    {
        _context = context;
    }

    public async Task<Account> RegisterAsync(string email, string password)
    {
        // E-posta adresi zaten kullanılıyor mu kontrol et
        if (await _context.Account.AnyAsync(x => x.Email == email))
        {
            throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");
        }

        // Şifreyi hash'le
        var passwordHash = HashPassword(password);

        // Yeni hesap oluştur
        var account = new Account(email, passwordHash);

        // Hesabı veritabanına ekle
        await _context.Account.AddAsync(account);
        await _context.SaveChangesAsync();

        return account;
    }

    public async Task<Account> LoginAsync(string email, string password)
    {
        // E-posta adresine göre hesabı bul
        var account = await _context.Account.FirstOrDefaultAsync(x => x.Email == email);

        // Hesap bulunamadıysa null dön
        if (account == null)
            return null;

        // Şifreyi doğrula
        if (!VerifyPassword(password, account.PasswordHash))
            return null;

        // Son giriş tarihini güncelle - IP ve User-Agent bilgilerini gerçek bir uygulamada almalısınız
        account.RecordLogin("127.0.0.1", "API Login", true);
        await _context.SaveChangesAsync();

        return account;
    }

    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
    }

    public async Task<Account> GetAccountByIdAsync(Guid userId)
    {
        return await _context.Account.FindAsync(userId);
    }

    public async Task<Account> GetAccountByEmailAsync(string email)
    {
        return await _context.Account.FirstOrDefaultAsync(x => x.Email == email);
    }
}
