using System.Diagnostics;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Metrics;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService, ILogger<AuthController> logger) : ControllerBase
{
    // Sadece IAuthService ve ILogger'ı enjekte etmemiz yeterli.
    // ITokenService artık AuthService'in içinde kullanılıyor.

    /// <summary>
    /// Sistemin ayakta olup olmadığını kontrol etmek için basit bir endpoint.
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "Healthy", version = "1.0.0" });
    }

    /// <summary>
    /// Yeni bir kullanıcı hesabı ve ona bağlı bir oyuncu karakteri oluşturur.
    /// Başarılı olduğunda token DÖNDÜRMEZ, kullanıcının ayrıca giriş yapması gerekir.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequestDto request)
    {
        try
        {
            // Gelen isteğin temel doğruluğunu kontrol et (Model Validation)
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Şifrelerin eşleşip eşleşmediğini kontrol et
            if (request.Password != request.ConfirmPassword)
            {
                return BadRequest(new { Message = "Şifreler eşleşmiyor." });
            }

            // Tüm işi servis katmanına devret
            var createdAccountDto = await authService.RegisterAsync(request);

            return createdAccountDto == null ?
                // Bu durum normalde RegisterAsync'in hata fırlatmasıyla yakalanır,
                // ama bir güvenlik katmanı olarak eklemek iyidir.
                StatusCode(500, new { Message = "Kayıt işlemi sırasında beklenmedik bir hata oluştu." }) :
                // Başarılı kayıttan sonra sadece bir onay mesajı dönüyoruz.
                Ok(new { Success = true, Message = "Hesap başarıyla oluşturuldu. Lütfen giriş yapın." });
        }
        catch (InvalidOperationException ex) // Kullanıcı adı/e-posta zaten var gibi beklenen hatalar için
        {
            return BadRequest(new { Message = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Register endpoint'inde beklenmedik hata.");
            return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
        }
    }

    /// <summary>
    /// Kullanıcıyı doğrular ve başarılı olursa, token ve gemi seçimi için
    /// gerekli olan tüm karakter verilerini içeren bir yanıt döndürür.
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequestDto request)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var authResponse = await authService.LoginAsync(request);

            // Servis null dönerse veya içindeki Success flag'i false ise, bu başarısız bir giriştir.
            if (authResponse is not { Success: true })
            {
                return Unauthorized(authResponse ?? new AuthResponseDto { Message = "E-posta veya şifre hatalı." });
            }

            MmoMetrics.SuccessfulLogins.Add(1);

            // Servisten gelen başarılı paketi doğrudan istemciye dönüyoruz.
            return Ok(authResponse);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Login endpoint'inde beklenmedik hata.");
            return StatusCode(500, new AuthResponseDto { Success = false, Message = "Sunucuda bir hata oluştu." });
        }
        finally
        {
            MmoMetrics.LoginDuration.Record(stopwatch.Elapsed.TotalSeconds);

        }
    }
}