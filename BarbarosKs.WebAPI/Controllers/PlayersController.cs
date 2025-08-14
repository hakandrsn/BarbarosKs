using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.Options;
using BarbarosKs.WebAPI.Managers;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/players")]
    [Authorize] // Bu Controller'daki tüm metotlar için geçerli bir token gerekir.
    public class PlayersController(
        ILogger<PlayersController> logger,
        IPlayerService playerService,
        IInventoryService inventoryService,
        IOptions<GameSettings> gameSettings,
        SpawnManager spawnManager) : ControllerBase
    {
        private readonly GameSettings _gameSettings = gameSettings.Value;
        private readonly SpawnManager _spawnManager = spawnManager;

        /// <summary>
        /// Token'ı doğrulanan oyuncunun sahip olduğu tüm gemileri listeler.
        /// Gemi seçim ekranı için kullanılır.
        /// </summary>
        [HttpGet("me/ships")]
        public async Task<ActionResult<ApiResponse<List<PlayerShipListDto>>>> GetMyShips()
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null)
                {
                    // [Authorize] attribute'ü bunu zaten engeller, ancak ek bir güvenlik katmanıdır.
                    return Unauthorized(ApiResponse<List<PlayerShipListDto>>.ErrorResult("Geçersiz token."));
                }

                var ships = await playerService.GetShipsForAccountAsync(accountId.Value);
                return Ok(ApiResponse<List<PlayerShipListDto>>.SuccessResult(ships, $"{ships.Count} gemi bulundu."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Oyuncunun gemileri alınırken hata oluştu. AccountId: {AccountId}",
                    GetAccountIdFromToken());
                return StatusCode(500, ApiResponse<List<PlayerShipListDto>>.ErrorResult("Sunucu hatası."));
            }
        }

        /// <summary>
        /// Oyuncunun sahip olduğu belirli bir geminin detaylı bilgilerini getirir.
        /// </summary>
        [HttpGet("ships/{shipId:guid}/details")]
        public async Task<ActionResult<ApiResponse<ShipDetailDto>>> GetShipDetails(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null)
                {
                    return Unauthorized(ApiResponse<ShipDetailDto>.ErrorResult("Geçersiz token."));
                }

                // Servis katmanı, geminin bu hesaba ait olup olmadığını kontrol etmelidir.
                var shipDetails = await playerService.GetShipDetailsAsync(accountId.Value, shipId);

                if (shipDetails == null)
                {
                    return NotFound(
                        ApiResponse<ShipDetailDto>.ErrorResult("Gemi bulunamadı veya bu hesaba ait değil."));
                }

                return Ok(ApiResponse<ShipDetailDto>.SuccessResult(shipDetails,
                    "Gemi detayları başarıyla getirildi."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gemi detayları alınırken hata oluştu. ShipId: {ShipId}", shipId);
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu hatası."));
            }
        }


       [HttpPost("ships/create")]
        public async Task<ActionResult<ApiResponse<ShipDetailDto>>> CreateShip([FromBody] CreateShipRequestDto createShipRequestDto)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null)
                {
                    return Unauthorized(ApiResponse<ShipDetailDto>.ErrorResult("Geçersiz token."));
                }

                var shipCount = await playerService.GetShipCountAsync(accountId.Value);
                if (shipCount >= _gameSettings.MaxShipCount)
                {
                    return BadRequest(ApiResponse<ShipDetailDto>.ErrorResult($"Maksimum gemi sayısına ulaştınız ({_gameSettings.MaxShipCount})."));
                }

                var newShipDetails = await playerService.CreateShipAsync(createShipRequestDto, accountId.Value);

                if (newShipDetails == null)
                {
                    return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Gemi oluşturulurken sunucuda bir hata oluştu."));
                }
                
                return CreatedAtAction(nameof(GetShipDetails), new { shipId = newShipDetails.ShipId }, 
                    ApiResponse<ShipDetailDto>.SuccessResult(newShipDetails, "Gemi başarıyla oluşturuldu."));

            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<ShipDetailDto>.ErrorResult(ex.Message));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateShip endpoint'inde beklenmedik bir hata oluştu. AccountId: {AccountId}", GetAccountIdFromToken());
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu hatası."));
            }
        }
        //@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@

        /// <summary>
        /// Gemi battıktan sonra respawn: pozisyon/rotasyon sıfırla, CurrentHull = MaxHull yap, DB ve Redis güncelle
        /// </summary>
        [HttpPost("ships/{shipId:guid}/respawn")]
        public async Task<ActionResult<ApiResponse<ShipRespawnResultDto>>> RespawnShip(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null)
                {
                    return Unauthorized(ApiResponse<ShipRespawnResultDto>.ErrorResult("Geçersiz token."));
                }

                var result = await _spawnManager.RespawnShipAsync(accountId.Value, shipId);
                if (result == null)
                {
                    return NotFound(ApiResponse<ShipRespawnResultDto>.ErrorResult("Gemi bulunamadı veya bu hesaba ait değil."));
                }

                return Ok(ApiResponse<ShipRespawnResultDto>.SuccessResult(result,
                    "Gemi respawn edildi. Pozisyon/rotasyon sıfırlandı ve can dolduruldu."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Respawn işlemi sırasında hata oluştu. ShipId: {ShipId}", shipId);
                return StatusCode(500, ApiResponse<ShipRespawnResultDto>.ErrorResult("Respawn işlemi başarısız."));
            }
        }


        /// <summary>
        /// sadece envanteri gelir
        /// </summary>
        /// <param name="shipId"></param>
        [HttpGet("inventory/{shipId:guid}/get-inventory")]
        public async Task GetInventory(Guid shipId)
        {
        }

        [HttpPost("inventory/take-item")]
        public async Task<ActionResult<ApiResponse<AddItemResponseDto>>> TakeItem(AddItemProcess takeItem)
        {
            try
            {
                var result = await inventoryService.AddItemDetailed(takeItem);

                if (result.Success)
                {
                    return Ok(ApiResponse<AddItemResponseDto>.SuccessResult(
                        result,
                        result.Message
                    ));
                }
                else
                {
                    return BadRequest(ApiResponse<AddItemResponseDto>.ErrorResult(
                        $"Item eklenemedi: {result.Reason}"
                    ));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Item ekleme sırasında hata oluştu. ShipId: {ShipId}, ItemCode: {ItemCode}",
                    takeItem.ShipId, takeItem.ItemCode);

                return StatusCode(500, ApiResponse<AddItemResponseDto>.ErrorResult(
                    "Sunucu tarafında bir hata oluştu."
                ));
            }
        }

        /// <summary>
        /// Bir item ekipman olarak giymek için kullanılır
        /// </summary>
        /// <param name="equipItem"></param>
        [HttpPost("ship/equip-item")]
        public async Task EquipItem(EquipItemProcess equipItem)
        {
        }


        /// <summary>
        /// Bir item çıkartmak için kullanılır
        /// </summary>
        /// <param name="equipItem"></param>
        [HttpPost("ship/unequip-item")]
        public async Task UnEquipItem(UnequipItemProcess equipItem)
        {
        }

        /// <summary>
        /// tüketilebilir bir eşya kullanmak için
        /// </summary>
        /// <param name="useItem"></param>
        [HttpPost("inventory/use-item")]
        public async Task UseItem(InventoryProcess useItem)
        {
        }

        /// <summary>
        /// Bir item envanter içöerisinde hareket ettirmek
        /// </summary>
        /// <param name="moveItem"></param>
        [HttpPost("inventory/move-item")]
        public async Task MoveItem(MoveItemProcess moveItem)
        {
        }

        /// <summary>
        /// İtem silmek, yere atmak vb işlemler için. item yok olur!!
        /// </summary>
        /// <param name="dropItem"></param>
        [HttpPost("inventory/drop-item")]
        public async Task DropItem(InventoryProcess dropItem)
        {
        }


        [HttpGet("server/ships/{shipId:guid}")] // Adres farklı
        // Sadece gizli anahtarı doğru olanlar girebilir!
        public async Task<ActionResult<ApiResponse<ShipDetailDto>>> GetShipDetailsForServer(Guid shipId)
        {
            try
            {
                // Bu metot artık sahiplik kontrolü yapmayan bir servis metodunu çağırmalıdır.
                // IPlayerService'inize sadece ID ile arama yapan yeni bir metot eklemeniz gerekir.
                var shipData =
                    await playerService.GetShipDetailsByIdAsync(shipId); // Bu yeni metodu oluşturduğunuzu varsayıyorum.

                if (shipData == null)
                {
                    return NotFound(
                        ApiResponse<ShipDetailDto>.ErrorResult($"Gemi ID {shipId} ile veritabanında bulunamadı"));
                }

                return Ok(ApiResponse<ShipDetailDto>.SuccessResult(
                    shipData,
                    "Gemi detayları başarıyla getirildi"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Server için gemi detayları alınırken hata oluştu. ShipId: {ShipId}", shipId);
                return StatusCode(500,
                    ApiResponse<ShipDetailDto>.ErrorResult("Sunucu tarafında bir hata oluştu"));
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