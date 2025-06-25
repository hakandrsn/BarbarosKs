using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Services;

public class AuthService(GameDbContext context) : IAuthService
{
    public async Task<Account?> RegisterAsync(string email, string password)
    {
        // E-posta adresi zaten kullanılıyor mu kontrol et
        if (await context.Accounts.AnyAsync(x => x.Email == email))
            throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");

        // Şifreyi hash'le
        var passwordHash = HashPassword(password);

        // Yeni hesap oluştur
        var account = new Account(email, passwordHash);

        // Hesabı veritabanına ekle
        await context.Accounts.AddAsync(account);
        await context.SaveChangesAsync();

        return account;
    }

    public async Task<Account?> LoginAsync(string email, string password)
    {
        // E-posta adresine göre hesabı bul
        var account = await context.Accounts.FirstOrDefaultAsync(x => x != null && x.Email == email);

        // Hesap bulunamadıysa null dön
        if (account == null)
            return null;

        // Şifreyi doğrula
        if (!VerifyPassword(password, account.PasswordHash))
            return null;

        // Son giriş tarihini güncelle - IP ve User-Agent bilgilerini gerçek bir uygulamada almalısınız
        account.RecordLogin("127.0.0.1", "API Login", true);
        await context.SaveChangesAsync();

        return account;
    }

    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, 12);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
    }

    public async Task<Account?> GetAccountByIdAsync(Guid userId)
    {
        return await context.Accounts.FindAsync(userId);
    }

    public async Task<Account?> GetAccountByEmailAsync(string? email)
    {
        return await context.Accounts.FirstOrDefaultAsync(x => x!.Email == email);
    }
}