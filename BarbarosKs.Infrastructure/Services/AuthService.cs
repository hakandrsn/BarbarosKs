using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging; // Logging için eklendi

namespace BarbarosKs.Infrastructure.Services
{
    // Bağımlılıkları (dependency) constructor'a eklemek en iyi yöntemdir.
    public class AuthService(GameDbContext context, ILogger<AuthService> logger) : IAuthService
    {
        public async Task<Account?> RegisterAsync(string email, string password)
        {
            logger.LogInformation("RegisterAsync çağrıldı: {Email}", email);

            if (await context.Accounts.AnyAsync(x => x.Email == email))
            {
                logger.LogWarning("Kayıt denemesi başarısız: E-posta zaten kullanılıyor - {Email}", email);
                throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");
            }

            var passwordHash = HashPassword(password);
            var account = new Account(email, passwordHash);

            await context.Accounts.AddAsync(account);
            await context.SaveChangesAsync();

            logger.LogInformation("Yeni kullanıcı başarıyla kaydedildi: {UserId}", account.Id);
            return account;
        }

        /// <summary>
        /// LoginAsync metodu, DbUpdateConcurrencyException hatasını önlemek için
        /// entity state'lerini açıkça yönetir.
        /// </summary>
        public async Task<Account?> LoginAsync(string email, string password)
        {
            // 1. Kullanıcıyı e-posta adresine göre bul.
            var account = await context.Accounts.FirstOrDefaultAsync(x => x.Email == email);

            // 2. Hesap bulunamadıysa veya şifre yanlışsa null dön.
            if (account == null || !VerifyPassword(password, account.PasswordHash))
            {
                logger.LogWarning("Başarısız giriş denemesi: {Email}", email);
                return null;
            }

            // 3. Başarılı giriş. Şimdi veritabanı kayıtlarını GÜVENLİ YÖNTEMLE güncelle.
            // Önceki "account.RecordLogin" çağrısı yerine, işlemleri burada açıkça yapıyoruz.
            
            // a) Account nesnesinin özelliklerini güncelle
            account.UpdateLastLoginDate();

            // b) Yeni bir AccountLoginHistory nesnesi oluştur
            var loginHistory = new AccountLoginHistory
            {
                AccountId = account.Id,
                LoginTime = DateTime.UtcNow,
                IsSuccessful = true,
                // TODO: Gerçek bir uygulamada bu bilgileri HttpContext'ten alın.
                IpAddress = "127.0.0.1", 
                UserAgent = "API Login"
            };

            // c) Yeni oluşturulan history nesnesini veritabanına eklenecek olarak işaretle
            await context.AccountLoginHistories.AddAsync(loginHistory);

            // 4. Tüm bu değişiklikleri (1 güncelleme, 1 ekleme) tek bir işlemde kaydet.
            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Bu hata artık gelmemeli, ama gelirse loglamak için burada tutuyoruz.
                logger.LogError(ex, "Login sırasında beklenmedik DbUpdateConcurrencyException hatası oluştu.");
                throw; // Hatayı yukarıya fırlat ki Controller yakalasın.
            }

            logger.LogInformation("Kullanıcı girişi başarılı ve loglandı: {UserId}", account.Id);

            // 5. Güncellenmiş account nesnesini geri dön.
            return account;
        }

        public string HashPassword(string password)
        {
            // Güvenlik için salt eklenmesi ve yapılandırılabilir bir "work factor" kullanılması önerilir.
            return BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));
        }

        public bool VerifyPassword(string password, string hashedPassword)
        {
            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
            }
            catch (Exception)
            {
                // Hatalı hash formatı gibi durumlarda false dönmek daha güvenlidir.
                return false;
            }
        }

        public async Task<Account?> GetAccountByIdAsync(Guid userId)
        {
            return await context.Accounts.FindAsync(userId);
        }

        public async Task<Account?> GetAccountByEmailAsync(string? email)
        {
            if (string.IsNullOrEmpty(email))
                return null;
                
            return await context.Accounts.FirstOrDefaultAsync(x => x.Email == email);
        }
    }
}