using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.WebAPI.Controllers
{
    /// <summary>
    /// Cannonball sistemi yönetimi için API controller'ı
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class CannonballController : ControllerBase
    {
        private readonly ICannonballService _cannonballService;
        private readonly ILogger<CannonballController> _logger;

        public CannonballController(ICannonballService cannonballService, ILogger<CannonballController> logger)
        {
            _cannonballService = cannonballService;
            _logger = logger;
        }

        #region CannonballType Management

        /// <summary>
        /// Tüm cannonball tiplerini getirir
        /// </summary>
        [HttpGet("types")]
        public async Task<ActionResult<IEnumerable<CannonballTypeDto>>> GetAllCannonballTypes()
        {
            try
            {
                var cannonballTypes = await _cannonballService.GetAllCannonballTypesAsync();
                return Ok(cannonballTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tiplerini getirme hatası");
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Aktif cannonball tiplerini getirir
        /// </summary>
        [HttpGet("types/active")]
        public async Task<ActionResult<IEnumerable<CannonballTypeDto>>> GetActiveCannonballTypes()
        {
            try
            {
                var cannonballTypes = await _cannonballService.GetActiveCannonballTypesAsync();
                return Ok(cannonballTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Aktif cannonball tiplerini getirme hatası");
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// ID'ye göre cannonball tipi getirir
        /// </summary>
        [HttpGet("types/{id:int}")]
        public async Task<ActionResult<CannonballTypeDto>> GetCannonballTypeById(int id)
        {
            try
            {
                var cannonballType = await _cannonballService.GetCannonballTypeByIdAsync(id);
                
                if (cannonballType == null)
                {
                    return NotFound(new { Message = $"ID {id} ile cannonball tipi bulunamadı." });
                }

                return Ok(cannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi getirme hatası (ID: {Id})", id);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Yeni cannonball tipi oluşturur (Admin)
        /// </summary>
        [HttpPost("types")]
        public async Task<ActionResult<CannonballTypeDto>> CreateCannonballType([FromBody] CreateCannonballTypeRequestDto request)
        {
            try
            {
                var createdCannonballType = await _cannonballService.CreateCannonballTypeAsync(request);

                if (createdCannonballType == null)
                {
                    return StatusCode(500, new { Message = "Cannonball tipi oluşturulamadı." });
                }

                _logger.LogInformation("✅ Yeni cannonball tipi oluşturuldu: {Name} (ID: {Id})", 
                    createdCannonballType.Name, createdCannonballType.Id);

                return CreatedAtAction(
                    nameof(GetCannonballTypeById), 
                    new { id = createdCannonballType.Id }, 
                    createdCannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi oluşturma sırasında beklenmedik hata");
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Cannonball tipini günceller (Admin)
        /// </summary>
        [HttpPut("types/{id:int}")]
        public async Task<ActionResult<CannonballTypeDto>> UpdateCannonballType(int id, [FromBody] CreateCannonballTypeRequestDto request)
        {
            try
            {
                var updatedCannonballType = await _cannonballService.UpdateCannonballTypeAsync(id, request);

                if (updatedCannonballType == null)
                {
                    return NotFound(new { Message = $"ID {id} ile cannonball tipi bulunamadı." });
                }

                _logger.LogInformation("✅ Cannonball tipi güncellendi: {Name} (ID: {Id})", 
                    updatedCannonballType.Name, updatedCannonballType.Id);

                return Ok(updatedCannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi güncelleme hatası (ID: {Id})", id);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Cannonball tipini siler (Admin)
        /// </summary>
        [HttpDelete("types/{id:int}")]
        public async Task<ActionResult> DeleteCannonballType(int id)
        {
            try
            {
                var success = await _cannonballService.DeleteCannonballTypeAsync(id);

                if (!success)
                {
                    return NotFound(new { Message = $"ID {id} ile cannonball tipi bulunamadı." });
                }

                _logger.LogInformation("✅ Cannonball tipi silindi: ID {Id}", id);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi silme hatası (ID: {Id})", id);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        #endregion

        #region Ship Cannonball Inventory

        /// <summary>
        /// Ship'in cannonball envanterini getirir
        /// </summary>
        [HttpGet("ship/{shipId}/inventory")]
        public async Task<ActionResult<IEnumerable<ShipCannonballInventoryDto>>> GetShipCannonballInventory(Guid shipId)
        {
            try
            {
                var inventory = await _cannonballService.GetShipCannonballInventoryAsync(shipId);
                return Ok(inventory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Ship cannonball envanteri getirme hatası: {ShipId}", shipId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Ship'e cannonball ekler
        /// </summary>
        [HttpPost("ship/{shipId}/add/{cannonballTypeId:int}")]
        public async Task<ActionResult> AddCannonballToShip(Guid shipId, int cannonballTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    return BadRequest(new { Message = "Quantity 0'dan büyük olmalıdır." });
                }

                var success = await _cannonballService.AddCannonballToShipAsync(shipId, cannonballTypeId, quantity);
                
                if (success)
                {
                    return Ok(new { success = true, message = $"Cannonball başarıyla eklendi (x{quantity})" });
                }
                else
                {
                    return BadRequest(new { success = false, message = "Cannonball ship'e eklenemedi" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Ship'e cannonball ekleme hatası: {ShipId}, {CannonballTypeId}", shipId, cannonballTypeId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Ship'in aktif cannonball tipini değiştirir
        /// </summary>
        [HttpPut("ship/{shipId}/active")]
        public async Task<ActionResult> SetActiveCannonball(Guid shipId, [FromBody] SetActiveCannonballRequestDto request)
        {
            try
            {
                var success = await _cannonballService.SetActiveCannonballAsync(shipId, request.CannonballTypeId);
                
                if (success)
                {
                    return Ok(new { success = true, message = "Aktif cannonball başarıyla değiştirildi" });
                }
                else
                {
                    return BadRequest(new { success = false, message = "Aktif cannonball değiştirilemedi" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Aktif cannonball değiştirme hatası: {ShipId}", shipId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Ship'in belirli bir cannonball tipini siler
        /// </summary>
        [HttpDelete("ship/{shipId}/remove/{cannonballTypeId:int}")]
        public async Task<ActionResult> RemoveCannonballFromShip(Guid shipId, int cannonballTypeId)
        {
            try
            {
                var success = await _cannonballService.RemoveCannonballFromShipAsync(shipId, cannonballTypeId);
                
                if (success)
                {
                    return Ok(new { success = true, message = "Cannonball başarıyla silindi" });
                }
                else
                {
                    return BadRequest(new { success = false, message = "Cannonball silinemedi" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Ship'ten cannonball silme hatası: {ShipId}, {CannonballTypeId}", shipId, cannonballTypeId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        #endregion

        #region Purchase System

        /// <summary>
        /// Cannonball satın alma
        /// </summary>
        [HttpPost("ship/{shipId}/purchase")]
        public async Task<ActionResult> PurchaseCannonball(Guid shipId, [FromBody] PurchaseCannonballRequestDto request)
        {
            try
            {
                if (request.Quantity <= 0)
                {
                    return BadRequest(new { Message = "Quantity 0'dan büyük olmalıdır." });
                }

                var cost = await _cannonballService.CalculatePurchaseCostAsync(request.CannonballTypeId, request.Quantity);
                var success = await _cannonballService.PurchaseCannonballAsync(shipId, request);
                
                if (success)
                {
                    return Ok(new { 
                        success = true, 
                        message = $"Cannonball başarıyla satın alındı (x{request.Quantity})",
                        cost = cost
                    });
                }
                else
                {
                    return BadRequest(new { success = false, message = "Cannonball satın alınamadı" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball satın alma hatası: {ShipId}", shipId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Cannonball satış fiyatını hesaplar
        /// </summary>
        [HttpGet("price/{cannonballTypeId:int}")]
        public async Task<ActionResult<int>> CalculatePurchaseCost(int cannonballTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                var cost = await _cannonballService.CalculatePurchaseCostAsync(cannonballTypeId, quantity);
                return Ok(new { cannonballTypeId, quantity, cost });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball fiyat hesaplama hatası: {CannonballTypeId}", cannonballTypeId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        #endregion

        #region Health Check

        /// <summary>
        /// Cannonball servisi health check
        /// </summary>
        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { 
                service = "CannonballService", 
                status = "healthy", 
                timestamp = DateTime.UtcNow 
            });
        }

        #endregion
    }
} 