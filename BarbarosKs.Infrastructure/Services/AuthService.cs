using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Player = BarbarosKs.Domain.Entities.Player;

namespace BarbarosKs.Infrastructure.Services
{
    // Bağımlılıkları (dependency) constructor'a eklemek en iyi yöntemdir.
    public class AuthService(
        GameDbContext context,
        IPlayerService playerService,
        ITokenService tokenService,
        ILogger<AuthService> logger) : IAuthService
    {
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

        /// <summary>
        /// Sadece Account ve Player oluşturur. Token oluşturmaz.
        /// </summary>
        public async Task<AccountDto?> RegisterAsync(RegisterRequestDto request)
        {
            logger.LogInformation("RegisterAsync çağrıldı: Email={Email}, Username={Username}", request.Email,
                request.Username);

            if (await context.Accounts.AnyAsync(x => x.Email == request.Email))
                throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");

            if (await context.Players.AnyAsync(p => p.Username == request.Username))
                throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");

            var passwordHash = HashPassword(request.Password);
            var newAccount = new Account(request.Email, passwordHash);
            var newPlayer = new Player(request.Username, newAccount.Id);
            newAccount.SetPlayer(newPlayer);

            await context.Accounts.AddAsync(newAccount);
            await context.SaveChangesAsync();

            logger.LogInformation("Yeni hesap ve oyuncu karakteri (gemisiz) başarıyla oluşturuldu: UserId={UserId}",
                newAccount.Id);

            return new AccountDto // Sadece temel bilgiyi dönüyoruz
            {
                Id = newAccount.Id,
                Email = newAccount.Email,
                CreatedAt = newAccount.CreatedAt
            };
        }

        /// <summary>
        /// Kimlik doğrular, tüm veriyi çeker ve token ile birlikte paketler.
        /// </summary>
        public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto request)
        {
            var accountEntity = await context.Accounts
                .FirstOrDefaultAsync(x => x.Email == request.Email);

            if (accountEntity == null || !VerifyPassword(request.Password, accountEntity.PasswordHash))
            {
                logger.LogWarning("Başarısız giriş denemesi: {Email}", request.Email);
                return null; // Controller bunu yakalayıp "hatalı şifre" mesajı dönecek
            }

            // Giriş başarılı, şimdi PlayerService'i kullanarak tüm veriyi çekelim.
            var characterData = await playerService.GetCharacterSelectionDataAsync(accountEntity.Id);

            // Token'ları oluşturalım.
            var token = tokenService.GenerateJwtToken(accountEntity);
            var refreshToken = tokenService.GenerateRefreshToken();

            accountEntity.UpdateLastLoginDate();
            await context.SaveChangesAsync();

            logger.LogInformation("Kullanıcı girişi başarılı ve tüm veriler çekildi: {UserId}", accountEntity.Id);

            return new AuthResponseDto
            {
                Success = true,
                Message = "Giriş başarılı.",
                Token = token,
                RefreshToken = refreshToken,
                CharacterData = characterData // Gemi seçimi için gereken tüm veri burada
            };
        }

        public Task<AuthResponseDto?> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            throw new NotImplementedException();
        }
    }
}