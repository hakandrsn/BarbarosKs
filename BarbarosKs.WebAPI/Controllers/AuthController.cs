using BarbarosKs.Application.Interfaces;
using BarbarosKs.core.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService, ITokenService tokenService, ILogger<AuthController> logger)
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
            logger.LogInformation("Register isteği alındı: {Email}", request?.Email);

            // Null kontrolü
            if (request == null)
            {
                logger.LogWarning("Register request null geldi");
                return BadRequest(new AuthResponseDto
                {
                    Success = false,
                    Message = "Geçersiz istek."
                });
            }

            // Şifrelerin eşleşip eşleşmediğini kontrol et
            if (request.Password != request.ConfirmPassword)
            {
                logger.LogWarning("Şifreler eşleşmiyor: {Email}", request.Email);
                return BadRequest(new AuthResponseDto
                {
                    Success = false,
                    Message = "Şifreler eşleşmiyor."
                });
            }

            logger.LogInformation("AuthService.RegisterAsync çağrılıyor: {Email}", request.Email);

            // Kullanıcıyı kaydet
            var user = await authService.RegisterAsync(request.Email, request.Password);

            logger.LogInformation("Kullanıcı kaydedildi: {UserId}", user?.Id);

            // JWT token oluştur
            var token = tokenService.GenerateJwtToken(user);
            var refreshToken = tokenService.GenerateRefreshToken();

            logger.LogInformation("Token oluşturuldu başarılı");

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Kayıt başarılı.",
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
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "InvalidOperationException: {Message}", ex.Message);
            return BadRequest(new AuthResponseDto
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Register sırasında beklenmeyen hata: {Message} - StackTrace: {StackTrace}",
                ex.Message, ex.StackTrace);
            return StatusCode(500, new AuthResponseDto
            {
                Success = false,
                Message = $"Kayıt işlemi sırasında bir hata oluştu: {ex.Message}"
            });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        try
        {
            logger.LogInformation("Login isteği alındı: {Email}", request.Email);

            if (request == null)
                return BadRequest(new AuthResponseDto { Success = false, Message = "Geçersiz istek." });

            // Kullanıcı girişi yapmayı dene
            var user = await authService.LoginAsync(request.Email, request.Password);

            // --- YENİ EKLENEN KONTROL ---
            // Eğer authService null döndürürse, kullanıcı adı veya şifre yanlıştır.
            if (user == null)
            {
                logger.LogWarning("Başarısız giriş denemesi: {Email}", request.Email);
                return Unauthorized(new AuthResponseDto // 401 Unauthorized hatası dönmek daha doğru
                {
                    Success = false,
                    Message = "E-posta veya şifre hatalı."
                });
            }
            // ---------------------------

            logger.LogInformation("Kullanıcı başarıyla giriş yaptı: {UserId}", user.Id);

            // JWT token oluştur
            var token = tokenService.GenerateJwtToken(user);
            var refreshToken = tokenService.GenerateRefreshToken();

            // TODO: Oluşturulan refreshToken'ı veritabanında kullanıcı ile ilişkilendirip kaydetmek gerekir.

            logger.LogInformation("Token'lar başarıyla oluşturuldu: {UserId}", user.Id);

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Giriş başarılı.",
                Token = token,
                RefreshToken = refreshToken,
                Expiration = DateTime.UtcNow.AddDays(7), // Token geçerlilik süresi
                User = new AccountDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt,
                    LastLoginDate = user.LastLoginDate
                }
            });
        }
        // Bu, beklediğimiz bir hata olabilir (örn: "Hesap kilitlendi").
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Giriş sırasında beklenen bir hata oluştu: {Email}", request.Email);
            return BadRequest(new AuthResponseDto
            {
                Success = false,
                Message = ex.Message
            });
        }
        // Bu ise beklenmedik, programsal bir hatadır.
        catch (Exception ex)
        {
            logger.LogError(ex, "Giriş işlemi sırasında beklenmedik hata: {Email}", request.Email);
            return StatusCode(500, new AuthResponseDto
            {
                Success = false,
                Message = "Sunucu tarafında beklenmedik bir hata oluştu."
            });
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