using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.Options;
using BarbarosKs.WebAPI.Managers;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/players")]
    [Authorize]
    public class PlayersController(
        ILogger<PlayersController> logger,
        IPlayerService playerService,
        IInventoryService inventoryService,
        IOptions<GameSettings> gameSettings,
        SpawnManager spawnManager,
        IConfiguration configuration) : ControllerBase
    {
        private readonly GameSettings _gameSettings = gameSettings.Value;

        // --- GEMİ LİSTELEME VE DETAY ---

        [HttpGet("me/ships")]
        public async Task<ActionResult<ApiResponse<List<PlayerShipListDto>>>> GetMyShips()
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null) return Unauthorized(ApiResponse<List<PlayerShipListDto>>.ErrorResult("Geçersiz token."));

                var ships = await playerService.GetShipsForAccountAsync(accountId.Value);
                return Ok(ApiResponse<List<PlayerShipListDto>>.SuccessResult(ships, $"{ships.Count} gemi bulundu."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gemiler listelenirken hata.");
                return StatusCode(500, ApiResponse<List<PlayerShipListDto>>.ErrorResult("Sunucu hatası."));
            }
        }

        [HttpGet("ships/{shipId:guid}/details")]
        public async Task<ActionResult<ApiResponse<ShipDetailDto>>> GetShipDetails(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null) return Unauthorized(ApiResponse<ShipDetailDto>.ErrorResult("Geçersiz token."));

                var shipDetails = await playerService.GetShipDetailsAsync(accountId.Value, shipId);

                if (shipDetails == null)
                    return NotFound(ApiResponse<ShipDetailDto>.ErrorResult("Gemi bulunamadı veya size ait değil."));

                return Ok(ApiResponse<ShipDataDto>.SuccessResult(shipDetails, "Gemi detayları getirildi."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gemi detayı alınırken hata.");
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu hatası."));
            }
        }

        [HttpPost("ships/create")]
        public async Task<ActionResult<ApiResponse<ShipDataDto>>> CreateShip([FromBody] CreateShipRequestDto createShipRequestDto)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null) return Unauthorized(ApiResponse<ShipDataDto>.ErrorResult("Geçersiz token."));

                var shipCount = await playerService.GetShipCountAsync(accountId.Value);
                if (shipCount >= _gameSettings.MaxShipCount)
                {
                    return BadRequest(ApiResponse<ShipDataDto>.ErrorResult($"Maksimum gemi sayısına ({_gameSettings.MaxShipCount}) ulaştınız."));
                }

                var newShipDetails = await playerService.CreateShipAsync(createShipRequestDto, accountId.Value);

                if (newShipDetails == null)
                    return StatusCode(500, ApiResponse<ShipDataDto>.ErrorResult("Gemi oluşturulamadı."));

                return CreatedAtAction(nameof(GetShipDetails), new { shipId = newShipDetails.Id },
                    ApiResponse<ShipDataDto>.SuccessResult(newShipDetails, "Gemi başarıyla oluşturuldu."));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<ShipDataDto>.ErrorResult(ex.Message));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "CreateShip hatası.");
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu hatası."));
            }
        }

        // --- OYUN İÇİ AKSİYONLAR ---

        [HttpPost("ships/{shipId:guid}/respawn")]
        public async Task<ActionResult<ApiResponse<ShipRespawnResultDto>>> RespawnShip(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null) return Unauthorized(ApiResponse<ShipRespawnResultDto>.ErrorResult("Geçersiz token."));

                var result = await spawnManager.RespawnShipAsync(accountId.Value, shipId);
                if (result == null)
                    return NotFound(ApiResponse<ShipRespawnResultDto>.ErrorResult("Gemi bulunamadı veya size ait değil."));

                return Ok(ApiResponse<ShipRespawnResultDto>.SuccessResult(result, "Gemi respawn edildi."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Respawn hatası.");
                return StatusCode(500, ApiResponse<ShipRespawnResultDto>.ErrorResult("Respawn işlemi başarısız."));
            }
        }

        // --- ENVANTER (Şu an sadece Ekleme var) ---

        /// <summary>
        /// Gemiye item ekler. (Test veya Loot için)
        /// </summary>
        [HttpPost("inventory/take-item")]
        public async Task<ActionResult<ApiResponse<bool>>> TakeItem(AddItemProcess takeItem)
        {
            try
            {
                // Basitleştirilmiş InventoryService metodunu kullanıyoruz:
                // Task<int> AddItemToShipAsync(Guid shipId, int itemCode, int quantity);
                
                // Not: Servis şu an sadece eklenen miktarı veya sonucu int dönüyor varsayalım.
                var resultQuantity = await inventoryService.AddItemToShipAsync(takeItem.ShipId, takeItem.ItemCode, takeItem.Quantity);

                if (resultQuantity > 0)
                {
                    return Ok(ApiResponse<bool>.SuccessResult(true, $"{resultQuantity} adet item gemiye eklendi."));
                }
                else
                {
                    return BadRequest(ApiResponse<bool>.ErrorResult("Item eklenemedi (Yer yok veya geçersiz item)."));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Item ekleme sırasında hata. ShipId: {ShipId}, ItemCode: {ItemCode}", takeItem.ShipId, takeItem.ItemCode);
                return StatusCode(500, ApiResponse<bool>.ErrorResult("Sunucu hatası."));
            }
        }

        /* NOT: Equip, UnEquip, UseItem, MoveItem, DropItem ve GetInventory metotları
           InventoryService tarafında henüz implemente edilmediği için kaldırılmıştır.
           Servis güncellendiğinde buraya eklenecektir.
        */

        // --- SUNUCU ENDPOINT ---

        [HttpGet("server/ships/{shipId:guid}")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponse<ShipDetailDto>>> GetShipDetailsForServer(
            Guid shipId, 
            [FromHeader(Name = "X-Server-Secret")] string serverSecret)
        {
            try
            {
                var configSecret = configuration["ServerSettings:SecretKey"];
                
                if (string.IsNullOrEmpty(configSecret) || serverSecret != configSecret)
                {
                    logger.LogWarning("Yetkisiz sunucu erişimi! IP: {Ip}", HttpContext.Connection.RemoteIpAddress);
                    return Unauthorized(ApiResponse<ShipDetailDto>.ErrorResult("Yetkisiz erişim."));
                }

                var shipData = await playerService.GetShipDetailsByIdAsync(shipId);

                if (shipData == null)
                    return NotFound(ApiResponse<ShipDetailDto>.ErrorResult("Gemi bulunamadı."));

                return Ok(ApiResponse<ShipDataDto>.SuccessResult(shipData, "Sunucu verisi."));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Server endpoint hatası.");
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu hatası."));
            }
        }

        private Guid? GetAccountIdFromToken()
        {
            var accountIdClaim = User.FindFirst("uid")?.Value;
            return Guid.TryParse(accountIdClaim, out var accountId) ? accountId : null;
        }
    }
}