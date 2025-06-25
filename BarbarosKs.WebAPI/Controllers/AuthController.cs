using BarbarosKs.core.DTOs;
using BarbarosKs.core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService, ITokenService tokenService, ILogger<AuthController> logger)
    : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequestDto request)
    {
        try
        {
            // Şifrelerin eşleşip eşleşmediğini kontrol et
            if (request.Password != request.ConfirmPassword)
            {
                return BadRequest(new AuthResponseDto
                {
                    Success = false,
                    Message = "Şifreler eşleşmiyor."
                });
            }

            // Kullanıcıyı kaydet
            var user = await authService.RegisterAsync(request.Email, request.Password);

            // JWT token oluştur
            var token = tokenService.GenerateJwtToken(user);
            var refreshToken = tokenService.GenerateRefreshToken();

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Kayıt başarılı.",
                Token = token,
                RefreshToken = refreshToken,
                Expiration = DateTime.UtcNow.AddDays(7),
                User = new AccountDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginDate
                }
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new AuthResponseDto
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Kayıt işlemi sırasında hata oluştu.");
            return StatusCode(500, new AuthResponseDto
            {
                Success = false,
                Message = "Kayıt işlemi sırasında bir hata oluştu."
            });
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        try
        {
            // Kullanıcı girişi yap
            var user = await authService.LoginAsync(request.Email, request.Password);

            // Kullanıcı bulunamadıysa veya şifre yanlışsa

            // JWT token oluştur
            var token = tokenService.GenerateJwtToken(user);
            var refreshToken = tokenService.GenerateRefreshToken();

            return Ok(new AuthResponseDto
            {
                Success = true,
                Message = "Giriş başarılı.",
                Token = token,
                RefreshToken = refreshToken,
                Expiration = DateTime.UtcNow.AddDays(7),
                User = new AccountDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginDate
                }
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Giriş işlemi sırasında hata oluştu.");
            return StatusCode(500, new AuthResponseDto
            {
                Success = false,
                Message = "Giriş işlemi sırasında bir hata oluştu."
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
            {
                return Unauthorized(new AuthResponseDto
                {
                    Success = false,
                    Message = "Geçersiz token."
                });
            }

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
                    Id = user.Id,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginDate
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
            {
                return Unauthorized(new AuthResponseDto
                {
                    Success = false,
                    Message = "Kimlik doğrulama başarısız."
                });
            }

            // Kullanıcıyı bul
            var user = await authService.GetAccountByIdAsync(Guid.Parse(userId));

            return Ok(new AccountDto
            {
                Id = user.Id,
                Email = user.Email,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginDate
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
