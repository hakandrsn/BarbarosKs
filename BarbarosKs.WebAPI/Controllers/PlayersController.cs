using BarbarosKs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BarbarosKs.core.DTOs;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Bu Controller'daki tüm metotlar için geçerli bir token gerekir.
    public class PlayersController(IPlayerService playerService, ILogger<PlayersController> logger)
        : ControllerBase
    {
        /// <summary>
        /// Giriş yapmış olan kullanıcının karakter profilini ve tüm gemilerini getirir.
        /// Gemi seçim ekranı için kullanılır.
        /// </summary>
        [HttpGet("me")] // Route: GET /api/Players/me
        public async Task<ActionResult<CharacterSelectionDto>> GetMyCharacter()
        {
            try
            {
                // Token'dan gelen kullanıcı ID'sini alıyoruz. "uid" claim'i ITokenService'de eklenmeli.
                var accountIdClaim = User.FindFirst("uid")?.Value;
                if (!Guid.TryParse(accountIdClaim, out var accountId))
                {
                    return Unauthorized(new { Message = "Geçersiz veya eksik token." });
                }

                var characterData = await playerService.GetCharacterSelectionDataAsync(accountId);

                if (characterData == null)
                {
                    // Bu, geçerli bir kullanıcı ama henüz bir oyuncu karakteri oluşturmamış demek olabilir.
                    return NotFound(new { Message = "Bu hesaba ait bir oyuncu karakteri bulunamadı." });
                }

                return Ok(characterData);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Kullanıcının karakter verileri alınırken bir hata oluştu.");
                return StatusCode(500, new { Message = "Sunucu tarafında bir hata oluştu." });
            }
        }
    }
}