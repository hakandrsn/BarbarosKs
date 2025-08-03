using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.player;
using BarbarosKs.Shared.DTOs.server;
using BarbarosKs.WebAPI.Managers;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/players")]
    // [Authorize] // Bu Controller'daki tüm metotlar için geçerli bir token gerekir.
    // [Authorize(Policy = "IsServer")]
    public class PlayersController(
        ILogger<PlayersController> logger,
        IPlayerService playerService,
        IInventoryService inventoryService,
        GameStateManager gameStateManager,
        ShipStatsManager shipStatsManager,
        ActiveCannonballManager activeCannonballManager) : ControllerBase
    {
        /// <summary>
        /// Player datasını getirir sadece ilişki yok
        /// </summary>
        /// <param name="accountId"></param>
        [HttpGet("me/{accountId:guid}")]
        public async Task GetPlayer(Guid accountId)
        {
        }

        /// <summary>
        /// Oyuncunun gemi listesini getirir ilişkisiz.
        /// </summary>
        /// <param name="playerId"></param>
        [HttpGet("{playerId:guid}/ships")]
        public async Task GetShips(Guid playerId)
        {
        }

        /// <summary>
        /// Playerın active ship ya da default olarak en son oluşturulan gemisini getirir. aynı zamanda hızlı başlamak için kullanılır
        /// Bu gemi tüm ilişkileri ile gelir. özelliklerini etkileyecek. ekiqup itemler gelirken normal itemları gelmez.
        /// </summary>
        /// <param name="shipId"></param>
        [HttpGet("ship/{shipId:guid}/get-active")]
        public async Task GetActiveShip(Guid shipId)
        {
        }

        /// <summary>
        /// Gemi seçim ekranında seçtiği gemi de çalışır.
        /// </summary>
        /// <param name="accountId">Account ID</param>
        /// <param name="shipId">Ship ID</param>
        [HttpGet("ship/{accountId:guid}/{shipId:guid}/set-active")]
        public async Task<ActionResult<ApiResponse<PlayerSessionDto>>> SetActiveShip(Guid accountId, Guid shipId)
        {
            try
            {
                logger.LogInformation("SetActiveShip çağrıldı. AccountId: {AccountId}, ShipId: {ShipId}", accountId, shipId);

                // 1. Ship'i getir ve player bilgilerini al
                var ship = await playerService.SetActiveShipAsync(accountId, shipId);
                if (ship == null)
                {
                    return NotFound(ApiResponse<PlayerSessionDto>.ErrorResult("Gemi bulunamadı veya oyuncuya ait değil"));
                }

                // 2. Player session oluştur
                var sessionData = new PlayerSessionData
                {
                    AccountId = accountId,
                    PlayerId = ship.PlayerId,
                    ShipId = shipId,
                    ConnectTime = DateTime.UtcNow,
                    IsActive = true,
                    ServerId = Environment.MachineName + "_" + Environment.ProcessId
                };

                // 3. Session'ı Redis'e kaydet
                await gameStateManager.CreatePlayerSessionAsync(sessionData);

                // 4. Ship stats'ını hesapla ve cache'le
                var shipStats = await shipStatsManager.GetRealTimeStatsAsync(shipId);

                // 5. Active cannonball sistemini initialize et
                await activeCannonballManager.OnPlayerConnectedAsync(ship.PlayerId);

                // 6. Response oluştur
                var response = new PlayerSessionDto
                {
                    AccountId = sessionData.AccountId,
                    PlayerId = sessionData.PlayerId,
                    ShipId = sessionData.ShipId,
                    ConnectTime = sessionData.ConnectTime,
                    ServerId = sessionData.ServerId,
                    ShipStats = shipStats
                };

                logger.LogInformation(
                    "Player session oluşturuldu. AccountId: {AccountId}, PlayerId: {PlayerId}, ShipId: {ShipId}",
                    sessionData.AccountId, sessionData.PlayerId, sessionData.ShipId);

                return Ok(ApiResponse<PlayerSessionDto>.SuccessResult(
                    response,
                    "Oyuncu başarıyla aktif gemiye bağlandı"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "SetActiveShip sırasında hata oluştu. AccountId: {AccountId}, ShipId: {ShipId}", 
                    accountId, shipId);

                return StatusCode(500, ApiResponse<PlayerSessionDto>.ErrorResult(
                    "Aktif gemi ayarlanırken hata oluştu"
                ));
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

        /// <summary>
        /// Oyuncunun aktif güllesini değiştirir
        /// </summary>
        /// <param name="playerId">Player ID</param>
        /// <param name="cannonballCode">Yeni aktif gülle kodu</param>
        [HttpPost("cannonball/{playerId:guid}/set-active/{cannonballCode:int}")]
        public async Task<ActionResult<ApiResponse<object>>> SetActiveCannonball(Guid playerId, int cannonballCode)
        {
            try
            {
                logger.LogInformation("SetActiveCannonball çağrıldı. PlayerId: {PlayerId}, CannonballCode: {CannonballCode}", 
                    playerId, cannonballCode);

                var result = await activeCannonballManager.SetActiveCannonballAsync(playerId, cannonballCode);

                if (result)
                {
                    var newActiveCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                    
                    logger.LogInformation("Active cannonball başarıyla değiştirildi. PlayerId: {PlayerId}, NewCannonball: {CannonballCode}", 
                        playerId, cannonballCode);

                    return Ok(ApiResponse<object>.SuccessResult(
                        new 
                        { 
                            PlayerId = playerId,
                            CannonballCode = cannonballCode,
                            ActiveCannonball = newActiveCannonball,
                            UpdatedAt = DateTime.UtcNow 
                        },
                        $"Aktif gülle başarıyla değiştirildi: {cannonballCode}"
                    ));
                }
                else
                {
                    logger.LogWarning("Active cannonball değiştirilemedi. PlayerId: {PlayerId}, CannonballCode: {CannonballCode}", 
                        playerId, cannonballCode);

                    return BadRequest(ApiResponse<object>.ErrorResult(
                        $"Aktif gülle değiştirilemedi. Gülle {cannonballCode} envanterinizde yok veya miktar yetersiz."
                    ));
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "SetActiveCannonball sırasında hata oluştu. PlayerId: {PlayerId}, CannonballCode: {CannonballCode}", 
                    playerId, cannonballCode);

                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Aktif gülle değiştirilirken hata oluştu"
                ));
            }
        }

        /// <summary>
        /// Oyuncunun gülle envanterini getirir
        /// </summary>
        /// <param name="playerId">Player ID</param>
        [HttpGet("cannonball/{playerId:guid}/inventory")]
        public async Task<ActionResult<ApiResponse<object>>> GetCannonballInventory(Guid playerId)
        {
            try
            {
                var activeCannonball = await activeCannonballManager.GetActiveCannonballAsync(playerId);
                var inventory = await activeCannonballManager.GetPlayerCannonballInventoryAsync(playerId);

                var result = new
                {
                    PlayerId = playerId,
                    ActiveCannonball = activeCannonball,
                    Inventory = inventory,
                    TotalCannonballs = inventory.Count,
                    TotalQuantity = inventory.Sum(i => i.Quantity),
                    CheckedAt = DateTime.UtcNow
                };

                return Ok(ApiResponse<object>.SuccessResult(
                    result,
                    $"Gülle envanteri başarıyla alındı. Toplam {inventory.Count} farklı gülle tipi."
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "GetCannonballInventory sırasında hata oluştu. PlayerId: {PlayerId}", playerId);

                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Gülle envanteri alınırken hata oluştu"
                ));
            }
        }

        /// <summary>
        /// Oyuncunun bağlantısını sonlandırır ve verileri DB'ye sync eder
        /// </summary>
        /// <param name="playerId">Player ID</param>
        [HttpPost("disconnect/{playerId:guid}")]
        public async Task<ActionResult<ApiResponse<object>>> PlayerDisconnect(Guid playerId)
        {
            try
            {
                logger.LogInformation("PlayerDisconnect çağrıldı. PlayerId: {PlayerId}", playerId);

                // Active cannonball verilerini DB'ye sync et
                await activeCannonballManager.OnPlayerDisconnectedAsync(playerId);

                // Game state'i temizle
                await gameStateManager.EndPlayerSessionAsync(playerId);

                logger.LogInformation("Player başarıyla disconnect edildi. PlayerId: {PlayerId}", playerId);

                return Ok(ApiResponse<object>.SuccessResult(
                    new { PlayerId = playerId, DisconnectedAt = DateTime.UtcNow },
                    "Oyuncu başarıyla çıkış yaptı, veriler kaydedildi"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "PlayerDisconnect sırasında hata oluştu. PlayerId: {PlayerId}", playerId);

                return StatusCode(500, ApiResponse<object>.ErrorResult(
                    "Oyuncu çıkışı sırasında hata oluştu"
                ));
            }
        }

        /// <summary>
        /// oyuncunun bağlantısı koptuğunda, çıktığında ve ya sunucu kapanmadan önce tüm oyuncular için çalışacak method.
        /// </summary>
        /// <param name="lasLocationAndRotation"></param>
        [HttpPost(
            "ship/set-last-location-and-rotation")] // Route: POST /api/Players/ships/set-last-location-and-rotation
        public async Task SetLastLocationAndRotation(SetLocationAndRotation lasLocationAndRotation)
        {
        }

        /// <summary>
        /// Oyuncunun sahip olduğu belirli bir geminin detaylı bilgilerini getirir.
        /// </summary>
        /// <param name="shipId">Detayları istenen geminin ID'si.</param>
        [HttpGet("ships/{shipId:guid}/details")] // Route: GET /api/Players/ships/{guid}/details
        public async Task<ActionResult<ApiResponse<ShipDetailDto>>> GetShipDetails(Guid shipId)
        {
            try
            {
                var accountId = GetAccountIdFromToken();
                if (accountId == null)
                {
                    return Unauthorized(ApiResponse<ShipDetailDto>.ErrorResult("Kimlik doğrulama gerekli"));
                }

                var shipDetails = await playerService.GetShipDetailsAsync(accountId.Value, shipId);

                if (shipDetails == null)
                {
                    return NotFound(ApiResponse<ShipDetailDto>.ErrorResult("Gemi bulunamadı veya size ait değil"));
                }

                return Ok(ApiResponse<Ship>.SuccessResult(
                    shipDetails,
                    "Gemi detayları başarıyla getirildi"
                ));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gemi detayları alınırken hata oluştu. UserId: {UserId}, ShipId: {ShipId}",
                    GetAccountIdFromToken(), shipId);
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu tarafında bir hata oluştu"));
            }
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
                return StatusCode(500, ApiResponse<ShipDetailDto>.ErrorResult("Sunucu tarafında bir hata oluştu"));
            }
        }

        /// <summary>
        /// Oyuncunun oyuna gireceği gemiyi seçer ve aktif olarak işaretler.
        /// </summary>
        /// <param name="shipId">Aktif olarak ayarlanacak geminin ID'si.</param>
        // [HttpPost("ships/{shipId:guid}/set-active")] // Route: POST /api/Players/ships/{guid}/set-active
        // public async Task<IActionResult> SetActiveShip(Guid shipId)
        // {
        //     try
        //     {
        //         var accountId = GetAccountIdFromToken();
        //         if (accountId == null) return Unauthorized();
        //
        //         var success = await playerService.SetActiveShipAsync(accountId.Value, shipId);
        //
        //         if (!success)
        //         {
        //             // Servis, gemi bulunamadığı veya oyuncuya ait olmadığı için false dönebilir.
        //             return BadRequest(new
        //             {
        //                 Success = false,
        //                 Message = "Gemi aktif olarak ayarlanamadı. Gemi bulunamadı veya size ait değil."
        //             });
        //         }
        //
        //         return Ok(new { Success = true, Message = "Aktif gemi başarıyla seçildi." });
        //     }
        //     catch (Exception ex)
        //     {
        //         logger.LogError(ex, "Aktif gemi ayarlanırken hata oluştu. UserId: {UserId}, ShipId: {ShipId}",
        //             GetAccountIdFromToken(), shipId);
        //         return StatusCode(500, new { Message = "Sunucu tarafında bir hata oluştu." });
        //     }
        // }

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