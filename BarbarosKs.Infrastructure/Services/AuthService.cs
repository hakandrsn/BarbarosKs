using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.Enums;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Player = BarbarosKs.Domain.Entities.Player;

namespace BarbarosKs.Infrastructure.Services
{
    public class AuthService(
        GameDbContext context,
        IPlayerService playerService,
        ITokenService tokenService,
        ILogger<AuthService> logger) : IAuthService
    {
        /// <summary>
        /// Account, Player ve varsayılan Ship'i tek ve basit bir SaveChanges çağrısıyla oluşturur.
        /// </summary>
        public async Task<AccountDto?> RegisterAsync(RegisterRequestDto request)
        {
            logger.LogInformation("RegisterAsync çağrıldı: Email={Email}, Username={Username}", request.Email,
                request.Username);

            if (await context.Accounts.AnyAsync(x => x.Email == request.Email))
                throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");

            if (await context.Players.AnyAsync(p => p.Username == request.Username))
                throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");

            // 1. Tüm nesneleri bellekte oluştur.
            var passwordHash = HashPassword(request.Password);
            var newAccount = new Account(request.Email, passwordHash);
            var newPlayer = new Player(request.Username, newAccount.Id, newAccount);

            // 2. Player'ın AddShip metoduyla gemiyi oluştur ve koleksiyona ekle.
            newPlayer.AddShip("Barbaros" + new Random(), ShipType.Gonzales);

            // 3. Player'ı Account'a ata.
            newAccount.SetPlayer(newPlayer);

            // ActiveShip ataması YAPMIYORUZ. Player'ın ActiveShipId'si null kalacak.

            // 4. Ana entity olan Account'u context'e ekle.
            await context.Accounts.AddAsync(newAccount);

            // 5. Tek bir SaveChanges çağrısı yap.
            // Artık hiçbir döngüsel bağımlılık olmadığı için bu işlem hatasız çalışacaktır.
            await context.SaveChangesAsync();

            logger.LogInformation(
                "Yeni hesap, oyuncu ve varsayılan gemi (aktif değil) başarıyla oluşturuldu: UserId={UserId}",
                newAccount.Id);

            // Başarılı kayıttan sonra basit bilgiyi dön.
            return new AccountDto
            {
                Id = newAccount.Id,
                Email = newAccount.Email,
                CreatedAt = newAccount.CreatedAt
            };
        }

        /// <summary>
        /// Kimlik doğrular, tüm veriyi (oyuncu profili ve gemiler dahil) çeker ve token ile birlikte paketler.
        /// </summary>
        public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto request)
        {
            // Login metodumuz zaten doğru çalıştığı için aynı kalıyor.
            // Artık Register'dan sonra bu metot çağrıldığında, kullanıcının gemisi de veride gelecek.
            var accountEntity = await context.Accounts
                .FirstOrDefaultAsync(x => x.Email == request.Email);

            if (accountEntity == null || !VerifyPassword(request.Password, accountEntity.PasswordHash))
            {
                logger.LogWarning("Başarısız giriş denemesi: {Email}", request.Email);
                return new AuthResponseDto { Success = false, Message = "E-posta veya şifre hatalı." };
            }

            var characterData = await playerService.GetCharacterSelectionDataAsync(accountEntity.Id);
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
                CharacterData = characterData
            };
        }

        public Task<AuthResponseDto?> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            throw new NotImplementedException();
        }

        // Diğer yardımcı metotlar
        private string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);

        private bool VerifyPassword(string password, string hashedPassword) =>
            BCrypt.Net.BCrypt.Verify(password, hashedPassword);
    }
}