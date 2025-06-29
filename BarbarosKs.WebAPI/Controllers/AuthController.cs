using BarbarosKs.Application.Interfaces;
using BarbarosKs.core.DTOs;
using BarbarosKs.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    IAuthService authService,
    ITokenService tokenService,
    ILogger<AuthController> logger)
    : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "Healthy", version = "1.0.0" });
    }

[HttpPost("register")]
public async Task<IActionResult> Register(RegisterRequestDto request)
{
    try
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Username))
        {
            return BadRequest(new AuthResponseDto { Success = false, Message = "Kullanıcı adı boş olamaz." });
        }
        
        if (request.Password != request.ConfirmPassword)
        {
            return BadRequest(new AuthResponseDto { Success = false, Message = "Şifreler eşleşmiyor." });
        }

        // Servise artık username'i de gönderiyoruz.
        var userAccountEntity = await authService.RegisterAsync(request.Email, request.Password, request.Username);

        if (userAccountEntity == null)
        {
            // Normalde RegisterAsync hata fırlatır ama yine de bir kontrol eklemek iyidir.
            return StatusCode(500, new AuthResponseDto { Success = false, Message = "Kayıt sırasında bir hata oluştu." });
        }

        var token = tokenService.GenerateJwtToken(userAccountEntity);
        var refreshToken = tokenService.GenerateRefreshToken();

        // Login'deki gibi, kayıt olduktan sonra da tüm veriyi tek seferde yolluyoruz.
        // Bu, oyuncunun kayıt olur olmaz gemi seçim ekranına geçmesini sağlar.
        var responseDto = new AuthResponseDto
        {
            Success = true,
            Message = "Kayıt başarılı.",
            Token = token,
            RefreshToken = refreshToken,
            User = new AccountDto
            {
                Id = userAccountEntity.Id,
                Email = userAccountEntity.Email,
                CreatedAt = userAccountEntity.CreatedAt,
                LastLoginDate = userAccountEntity.LastLoginDate,
                Player = new PlayerDto // Player bilgisini de ekliyoruz
                {
                    Id = userAccountEntity.Player.Id,
                    Username = userAccountEntity.Player.Username,
                    Level = userAccountEntity.Player.Level,
                    Ships = userAccountEntity.Player.Ships.Select(ship => new ShipSummaryDto
                    {
                        Id = ship.Id,
                        Name = ship.Name,
                        Level = ship.Level,
                        IsActive = ship.IsActive
                    }).ToList()
                }
            }
        };

        return Ok(responseDto);
    }
    catch (InvalidOperationException ex) // E-posta/kullanıcı adı zaten var gibi hatalar için
    {
        return BadRequest(new AuthResponseDto { Success = false, Message = ex.Message });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Register sırasında beklenmeyen hata.");
        return StatusCode(500, new AuthResponseDto { Success = false, Message = "Sunucuda beklenmedik bir hata oluştu." });
    }
}

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto? request)
    {
        try
        {
            if (request == null) return BadRequest("Geçersiz istek.");

            // Adım 1: Servis, artık bize içinde Player ve Ships olan dolu bir Account entity'si veriyor.
            var userAccountEntity = await authService.LoginAsync(request.Email, request.Password);

            if (userAccountEntity == null)
            {
                return Unauthorized(new AuthResponseDto { Success = false, Message = "E-posta veya şifre hatalı." });
            }

            // Adım 2: Token'ımızı oluşturalım.
            var token = tokenService.GenerateJwtToken(userAccountEntity);
            var refreshToken = tokenService.GenerateRefreshToken();

            // Adım 3: Gelen dolu Entity'yi, DTO'ya manuel olarak dönüştürelim (Mapping).
            // Bu işlem için AutoMapper kütüphanesi şiddetle tavsiye edilir, ancak manuel hali budur:
            var responseDto = new AuthResponseDto
            {
                Success = true,
                Message = "Giriş başarılı.",
                Token = token,
                RefreshToken = refreshToken,
                User = new AccountDto
                {
                    Id = userAccountEntity.Id,
                    Email = userAccountEntity.Email,
                    CreatedAt = userAccountEntity.CreatedAt,
                    LastLoginDate = userAccountEntity.LastLoginDate,
                    Player = new PlayerDto
                    {
                        Id = userAccountEntity.Player.Id,
                        Username = userAccountEntity.Player.Username,
                        Level = userAccountEntity.Player.Level,
                        // ... PlayerDto'nun diğer alanları ...
                        Ships = userAccountEntity.Player.Ships.Select(ship => new ShipSummaryDto
                        {
                            Id = ship.Id,
                            Name = ship.Name,
                            Level = ship.Level,
                            IsActive = ship.IsActive
                        }).ToList()
                    }
                }
            };

            return Ok(responseDto);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Login işlemi sırasında beklenmedik bir hata oluştu.");
            return StatusCode(500, new AuthResponseDto { Success = false, Message = "Sunucuda bir hata oluştu." });
        }
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(RefreshTokenRequestDto request)
    {
        try
        {
            // Token'dan e-posta adresini çıkar
            var email = tokenService.GetEmailFromToken(request.Token);
            if (string.IsNullOrEmpty(email))
                return Unauthorized(new AuthResponseDto
                {
                    Success = false,
                    Message = "Geçersiz token."
                });

            // E-posta adresine göre kullanıcıyı bul
            var user = await authService.GetAccountByEmailAsync(email);

            // Yeni token oluştur
            var token = tokenService.GenerateJwtToken(user);
            var refreshToken = tokenService.GenerateRefreshToken();

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Token yenilendi.",
                Token = token,
                RefreshToken = refreshToken,
                Expiration = DateTime.UtcNow.AddDays(7),
                User = new AccountDto
                {
                    Id = user!.Id,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt,
                    LastLoginDate = user.LastLoginDate
                }
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Token yenileme işlemi sırasında hata oluştu.");
            return StatusCode(500, new AuthResponseDto
            {
                Success = false,
                Message = "Token yenileme işlemi sırasında bir hata oluştu."
            });
        }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        try
        {
            // Kullanıcı ID'sini al
            var userId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new AuthResponseDto
                {
                    Success = false,
                    Message = "Kimlik doğrulama başarısız."
                });

            // Kullanıcıyı bul
            var user = await authService.GetAccountByIdAsync(Guid.Parse(userId));

            return Ok(new AccountDto
            {
                Id = user!.Id,
                Email = user.Email,
                CreatedAt = user.CreatedAt,
                LastLoginDate = user.LastLoginDate
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Kullanıcı bilgileri alınırken hata oluştu.");
            return StatusCode(500, new AuthResponseDto
            {
                Success = false,
                Message = "Kullanıcı bilgileri alınırken bir hata oluştu."
            });
        }
    }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        // Burada istemci tarafında token'ın silinmesi gerektiğine dair bir yanıt dönebiliriz
        // Sunucu tarafında bir işlem yapılmasına gerek yok, istemci token'ı silecek
        return Ok(new AuthResponseDto
        {
            Success = true,
            Message = "Çıkış başarılı."
        });
    }
}