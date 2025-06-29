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
        public async Task<Account?> RegisterAsync(string email, string password, string username)
        {
            logger.LogInformation("RegisterAsync çağrıldı: Email={Email}, Username={Username}", email, username);

            // Gerekli kontroller
            if (await context.Accounts.AnyAsync(x => x.Email == email))
            {
                throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");
            }
            if (await context.Players.AnyAsync(p => p.Username == username))
            {
                throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");
            }

            // 1. Şifreyi hash'le
            var passwordHash = HashPassword(password);

            // 2. Yeni Account nesnesini oluştur
            var newAccount = new Account(email, passwordHash);

            // 3. Yeni Player nesnesini oluştur (henüz gemisi yok)
            var newPlayer = new Player(username, newAccount.Id, newAccount);

            // 4. Account ve Player arasındaki ilişkiyi kur
            newAccount.SetPlayer(newPlayer);
    
            // --- DÖNGÜYE NEDEN OLAN GEMİ OLUŞTURMA KODU KALDIRILDI ---
            // newPlayer.AddShip(...); // BU SATIR SİLİNDİ

            // 5. Sadece ana entity olan Account'u context'e ekle. EF Core ilişkili Player'ı da ekleyecektir.
            await context.Accounts.AddAsync(newAccount);
    
            // 6. Değişiklikleri tek bir transaction olarak kaydet.
            // Artık döngüsel bağımlılık olmadığı için bu işlem başarılı olacaktır.
            await context.SaveChangesAsync();

            logger.LogInformation("Yeni hesap ve oyuncu karakteri (gemisiz) başarıyla oluşturuldu: UserId={UserId}", newAccount.Id);
    
            // Kayıt sonrası Login'deki gibi tam veri döndürmek için, ilişkileri dolu olan hesabı tekrar çekiyoruz.
            // Bu sorgu artık hata vermeyecektir ve Player'ın Ships listesi boş gelecektir.
            return await context.Accounts
                .Include(a => a.Player)
                .ThenInclude(p => p.Ships)
                .FirstOrDefaultAsync(a => a.Id == newAccount.Id);
        }
        /// <summary>
        /// LoginAsync metodu, DbUpdateConcurrencyException hatasını önlemek için
        /// entity state'lerini açıkça yönetir.
        /// </summary>
        public async Task<Account?> LoginAsync(string email, string password)
        {
            // --- YENİ VE EN ÖNEMLİ KISIM ---
            // Kullanıcıyı çekerken, ona bağlı olan Player ve Player'a bağlı olan Ships verilerini de
            // sorguya dahil etmesi için .Include() ve .ThenInclude() kullanıyoruz.
            var account = await context.Accounts
                .Include(a => a.Player)
                .ThenInclude(p => p.Ships) // Player'ın gemilerini de getir
                .FirstOrDefaultAsync(x => x.Email == email);
            // ------------------------------------

            // Hesap bulunamadıysa null dön
            if (account == null)
                return null;

            // Şifreyi doğrula
            if (!VerifyPassword(password, account.PasswordHash))
                return null;

            // Son giriş tarihini güncelle
            account.UpdateLastLoginDate();

            // Not: LoginHistory ekleme mantığı burada kalabilir.
            await context.SaveChangesAsync();

            // Artık 'account' nesnesi, içinde Player ve Player.Ships verileri dolu bir şekilde geri dönecek.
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