using System.Diagnostics;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.WebAPI.Metrics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory; // Cache için gerekli

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    IAuthService authService, 
    ILogger<AuthController> logger,
    IMemoryCache memoryCache) : ControllerBase // MemoryCache'i buraya ekledik
{
    // --- SABİTLER ---
    private const string RegisterRateKeyPrefix = "Rate_Reg_";
    private const string LoginRateKeyPrefix = "Rate_Login_";
    private const string LoginFailCountKeyPrefix = "Login_Fail_";
    private const string BlockedIpKeyPrefix = "Block_Ip_";

    /// <summary>
    /// Sistemin ayakta olup olmadığını kontrol etmek için basit bir endpoint.
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "Healthy", version = "1.0.0" });
    }

    /// <summary>
    /// Yeni bir kullanıcı hesabı oluşturur.
    /// KURAL: Aynı IP adresinden 30 saniyede sadece 1 kez istek atılabilir.
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequestDto request)
    {
        var ipAddress = GetClientIp();

        // 1. Rate Limit Kontrolü (30 saniye)
        if (memoryCache.TryGetValue($"{RegisterRateKeyPrefix}{ipAddress}", out _))
        {
            return StatusCode(429, new { Message = "Çok sık kayıt denemesi yapıyorsunuz. Lütfen 30 saniye bekleyin." });
        }

        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (request.Password != request.ConfirmPassword)
            {
                return BadRequest(new { Message = "Şifreler eşleşmiyor." });
            }

            var createdAccountDto = await authService.RegisterAsync(request);

            // Başarılı işlem sonrası veya işlem sırasında IP'yi 30 saniye kilitliyoruz (Spam koruması)
            var cacheOptions = new MemoryCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromSeconds(30));
            memoryCache.Set($"{RegisterRateKeyPrefix}{ipAddress}", true, cacheOptions);

            return createdAccountDto == null ?
                StatusCode(500, new { Message = "Kayıt işlemi sırasında beklenmedik bir hata oluştu." }) :
                Ok(new { Success = true, Message = "Hesap başarıyla oluşturuldu. Lütfen giriş yapın." });
        }
        catch (InvalidOperationException ex)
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
    /// Kullanıcıyı doğrular.
    /// KURAL 1: 5 saniye aralıklarla istek atılabilir.
    /// KURAL 2: 10 başarısız denemede IP engellenir (Örn: 15 dakika).
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequestDto request)
    {
        var stopwatch = Stopwatch.StartNew();
        var ipAddress = GetClientIp();

        // 1. Engellenmiş IP Kontrolü (Ban check)
        if (memoryCache.TryGetValue($"{BlockedIpKeyPrefix}{ipAddress}", out _))
        {
            return StatusCode(429, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Çok fazla başarısız deneme yaptınız. Erişiminiz geçici olarak engellendi." 
            });
        }

        // 2. Hız Limiti Kontrolü (5 saniye)
        if (memoryCache.TryGetValue($"{LoginRateKeyPrefix}{ipAddress}", out _))
        {
            return StatusCode(429, new AuthResponseDto 
            { 
                Success = false, 
                Message = "Lütfen tekrar denemeden önce 5 saniye bekleyin." 
            });
        }

        // Hız limiti için cache set et (5 saniye)
        memoryCache.Set($"{LoginRateKeyPrefix}{ipAddress}", true, TimeSpan.FromSeconds(5));

        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var authResponse = await authService.LoginAsync(request);

            // BAŞARISIZ GİRİŞ
            if (authResponse is not { Success: true })
            {
                HandleFailedLoginAttempt(ipAddress); // Hata sayacını artır
                return Unauthorized(authResponse ?? new AuthResponseDto { Message = "E-posta veya şifre hatalı." });
            }

            // BAŞARILI GİRİŞ
            MmoMetrics.SuccessfulLogins.Add(1);
            
            // Başarılı girişte hata sayacını sıfırla (Opsiyonel: İstersen sıfırlamayabilirsin ama sıfırlamak adildir)
            memoryCache.Remove($"{LoginFailCountKeyPrefix}{ipAddress}");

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

    // --- YARDIMCI METOTLAR ---

    /// <summary>
    /// Başarısız giriş denemelerini sayar ve limiti aşarsa IP'yi engeller.
    /// </summary>
    private void HandleFailedLoginAttempt(string ipAddress)
    {
        var key = $"{LoginFailCountKeyPrefix}{ipAddress}";
        
        // Mevcut hata sayısını al, yoksa 0'dan başla
        memoryCache.TryGetValue(key, out int currentFailCount);
        currentFailCount++;

        if (currentFailCount >= 10)
        {
            // 10. hatada kullanıcıyı engelle (Örneğin 15 dakika)
            var banDuration = TimeSpan.FromMinutes(15);
            memoryCache.Set($"{BlockedIpKeyPrefix}{ipAddress}", true, banDuration);
            
            // Hata sayacını temizleyebiliriz çünkü artık bloklu
            memoryCache.Remove(key); 
            
            logger.LogWarning($"IP Adresi bloklandı: {ipAddress}. Sebep: 10 başarısız giriş denemesi.");
        }
        else
        {
            // Hata sayacını güncelle ve süresini uzat (Örneğin son hatadan 1 saat sonra sayaç sıfırlanır)
            memoryCache.Set(key, currentFailCount, TimeSpan.FromHours(1));
        }
    }

    /// <summary>
    /// İsteği yapanın IP adresini güvenli şekilde almaya çalışır.
    /// </summary>
    private string GetClientIp()
    {
        // X-Forwarded-For header'ı proxy/load balancer arkasında isek gerçek IP'yi taşır.
        if (Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedIp))
        {
            return forwardedIp.FirstOrDefault() ?? "Unknown";
        }

        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
    }
}