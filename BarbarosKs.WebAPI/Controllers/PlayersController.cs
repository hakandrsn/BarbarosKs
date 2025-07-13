using BarbarosKs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
     // [Authorize] // Bu Controller'daki tüm metotlar için geçerli bir token gerekir.
    [AllowAnonymous] 
    public class PlayersController(IPlayerService playerService, ILogger<PlayersController> logger)
        : ControllerBase
    {
        /// <summary>
        /// Giriş yapmış olan kullanıcının kendi karakter profilini ve tüm gemilerinin özetini getirir.
        /// Gemi seçim ekranı için kullanılır.
        /// </summary>
        [HttpGet("me")] // Route: GET /api/Players/me
        public async Task<ActionResult<CharacterSelectionDto>> GetMyCharacter()
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                Console.WriteLine($"Token'deki uid claim'i: {accountId}");
                if (accountId == null)
                {
                    return Unauthorized(new { Message = "Geçersiz veya eksik token." });
                }

                var characterData = await playerService.GetCharacterSelectionDataAsync(accountId.Value);

                if (characterData == null)
                {
                    return NotFound(new { Message = "Bu hesaba ait bir oyuncu karakteri bulunamadı." });
                }

                return Ok(characterData);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Kullanıcının karakter verileri alınırken bir hata oluştu. UserId: {UserId}", GetAccountIdFromToken());
                return StatusCode(500, new { Message = "Sunucu tarafında bir hata oluştu." });
            }
        }
        
        /// <summary>
        /// Oyuncunun sahip olduğu belirli bir geminin detaylı bilgilerini getirir.
        /// </summary>
        /// <param name="shipId">Detayları istenen geminin ID'si.</param>
        [HttpGet("ships/{shipId:guid}/details")] // Route: GET /api/Players/ships/{guid}/details
        public async Task<ActionResult<ShipDetailDto>> GetShipDetails(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null) return Unauthorized();

                var shipDetails = await playerService.GetShipDetailsAsync(accountId.Value, shipId);

                if (shipDetails == null)
                {
                    return NotFound(new { Message = "Gemi bulunamadı veya size ait değil." });
                }

                return Ok(new { Success = true, Data = shipDetails, Message = "Gemi detayları başarıyla getirildi." });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gemi detayları alınırken hata oluştu. UserId: {UserId}, ShipId: {ShipId}", GetAccountIdFromToken(), shipId);
                return StatusCode(500, new { Message = "Sunucu tarafında bir hata oluştu." });
            }
        }
        
        [HttpGet("server/ships/{shipId:guid}")] // Adres farklı
        [Authorize(Policy = "IsServer")] // Sadece gizli anahtarı doğru olanlar girebilir!
        public async Task<IActionResult> GetShipDetailsForServer(Guid shipId)
        {
            // Bu metot artık sahiplik kontrolü yapmayan bir servis metodunu çağırmalıdır.
            // IPlayerService'inize sadece ID ile arama yapan yeni bir metot eklemeniz gerekir.
            var shipData = await playerService.GetShipDetailsByIdAsync(shipId); // Bu yeni metodu oluşturduğunuzu varsayıyorum.

            if (shipData == null)
            {
                return NotFound(new { message = $"Gemi ID {shipId} ile veritabanında bulunamadı." });
            }
            return Ok(new { Success = true, Data = shipData, Message = "Gemi detayları başarıyla getirildi." });
        }

        /// <summary>
        /// Oyuncunun oyuna gireceği gemiyi seçer ve aktif olarak işaretler.
        /// </summary>
        /// <param name="shipId">Aktif olarak ayarlanacak geminin ID'si.</param>
        [HttpPost("ships/{shipId:guid}/set-active")] // Route: POST /api/Players/ships/{guid}/set-active
        public async Task<IActionResult> SetActiveShip(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null) return Unauthorized();

                var success = await playerService.SetActiveShipAsync(accountId.Value, shipId);

                if (!success)
                {
                    // Servis, gemi bulunamadığı veya oyuncuya ait olmadığı için false dönebilir.
                    return BadRequest(new { Success = false, Message = "Gemi aktif olarak ayarlanamadı. Gemi bulunamadı veya size ait değil." });
                }
                
                return Ok(new { Success = true, Message = "Aktif gemi başarıyla seçildi." });
            }
            catch(Exception ex)
            {
                logger.LogError(ex, "Aktif gemi ayarlanırken hata oluştu. UserId: {UserId}, ShipId: {ShipId}", GetAccountIdFromToken(), shipId);
                return StatusCode(500, new { Message = "Sunucu tarafında bir hata oluştu." });
            }
        }

        /// <summary>
        /// Token içindeki 'uid' claim'ini okuyarak kullanıcının hesap ID'sini döndürür.
        /// </summary>
        private Guid? GetAccountIdFromToken()
        {
            var accountIdClaim = User.FindFirst("uid")?.Value;
            return Guid.TryParse(accountIdClaim, out var accountId) ? accountId : null;
        }
    }
}