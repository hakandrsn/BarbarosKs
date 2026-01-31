using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Infrastructure.Factories; // Factory namespace
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums; // ShipType için
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.Infrastructure.Services
{
    public class AuthService(
        GameDbContext context,
        ShipFactory shipFactory, // Factory Inject Edildi
        ITokenService tokenService,
        ILogger<AuthService> logger) : IAuthService
    {
        public async Task<RegisterResponseDto?> RegisterAsync(RegisterRequestDto request)
        {
            logger.LogInformation("RegisterAsync çağrıldı: Email={Email}, Username={Username}", request.Email, request.Username);

            // 1. Validasyon
            if (await context.Accounts.AnyAsync(x => x.Email == request.Email))
                throw new InvalidOperationException("Bu e-posta adresi zaten kullanılıyor.");

            if (await context.Players.AnyAsync(p => p.Username == request.Username))
                throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");

            // 2. Account ve Player oluştur (Bellekte)
            var passwordHash = HashPassword(request.Password);
            var newAccount = new Account(request.Email, passwordHash);
            var newPlayer = new Player(request.Username, newAccount.Id, newAccount);

            // 3. FACTORY kullanarak Başlangıç Gemisini Oluştur (Gonzales - Varsayılan)
            // Factory, tüm statları ve başlangıç itemlarını otomatik ayarlayacak.
            var starterShip = await shipFactory.CreateShipAsync(
                ShipType.Gonzales, 
                $"{newPlayer.Username}'s Ship", 
                newPlayer.Id, 
                newAccount.Id
            );

            // 4. Veritabanına Ekle
            // Player'a gemiyi eklemiyoruz, Ship'i direkt context'e ekliyoruz çünkü ilişkiler ID üzerinden kurulu.
            await context.Accounts.AddAsync(newAccount);
            await context.Players.AddAsync(newPlayer);
            await context.Ships.AddAsync(starterShip);

            // 5. Kaydet
            await context.SaveChangesAsync();

            logger.LogInformation("Kayıt başarılı: UserId={UserId}, ShipId={ShipId}", newAccount.Id, starterShip.Id);

            return new RegisterResponseDto
            {
                Id = newAccount.Id,
                Email = newAccount.Email,
                CreatedAt = newAccount.CreatedAt
            };
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto request)
        {
            // 1. Kullanıcıyı Bul
            var accountEntity = await context.Accounts
                .FirstOrDefaultAsync(x => x.Email == request.Email);

            // 2. Şifre Kontrolü
            if (accountEntity == null || !VerifyPassword(request.Password, accountEntity.PasswordHash))
            {
                logger.LogWarning("Başarısız giriş denemesi: {Email}", request.Email);
                return new AuthResponseDto { Success = false, Message = "E-posta veya şifre hatalı." };
            }

            // 3. Token Üret
            var token = tokenService.GenerateJwtToken(accountEntity);
            var refreshToken = tokenService.GenerateRefreshToken();

            // 4. Son Giriş Güncelle
            accountEntity.UpdateLastLoginDate();
            await context.SaveChangesAsync();

            logger.LogInformation("Giriş başarılı: {UserId}", accountEntity.Id);

            // 5. Yanıt Dön (Token ile)
            return new AuthResponseDto
            {
                Success = true,
                Message = "Giriş başarılı.",
                Token = token,
                RefreshToken = refreshToken,
            };
        }

        public Task<RefreshTokenResponseDto?> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            throw new NotImplementedException();
        }

        private string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password);

        private bool VerifyPassword(string password, string hashedPassword) => BCrypt.Net.BCrypt.Verify(password, hashedPassword);
    }
}