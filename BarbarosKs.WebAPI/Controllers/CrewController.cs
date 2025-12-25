using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.AspNetCore.Mvc;

namespace BarbarosKs.WebAPI.Controllers
{
    /// <summary>
    /// Crew sistem yönetimi için API controller'ı
    /// Temiz, kaliteli ve RESTful yapı ile yazılmıştır
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class CrewController(ICrewService crewService, ILogger<CrewController> logger) : ControllerBase
    {
        private readonly ICrewService _crewService = crewService ?? throw new ArgumentNullException(nameof(crewService));
        private readonly ILogger<CrewController> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        #region CrewType Endpoints

        /// <summary>
        /// Tüm crew tiplerini getirir
        /// </summary>
        /// <returns>Tüm crew tipleri</returns>
        [HttpGet("types")]
        public async Task<ActionResult<IEnumerable<CrewTypeDto>>> GetAllCrewTypes()
        {
            try
            {
                var crewTypes = await _crewService.GetAllCrewTypesAsync();
                return Ok(crewTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all crew types");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Aktif crew tiplerini getirir
        /// </summary>
        /// <returns>Aktif crew tipleri</returns>
        [HttpGet("types/active")]
        public async Task<ActionResult<IEnumerable<CrewTypeDto>>> GetActiveCrewTypes()
        {
            try
            {
                var crewTypes = await _crewService.GetActiveCrewTypesAsync();
                return Ok(crewTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving active crew types");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Belirli role'e göre crew tiplerini getirir
        /// </summary>
        /// <param name="role">Crew role'ü</param>
        /// <returns>Belirli role'deki crew tipleri</returns>
        [HttpGet("types/by-role/{role}")]
        public async Task<ActionResult<IEnumerable<CrewTypeDto>>> GetCrewTypesByRole(CrewRole role)
        {
            try
            {
                var crewTypes = await _crewService.GetCrewTypesByRoleAsync(role);
                return Ok(crewTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew types for role {Role}", role);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Belirli tier'e göre crew tiplerini getirir
        /// </summary>
        /// <param name="tier">Crew tier'ı</param>
        /// <returns>Belirli tier'deki crew tipleri</returns>
        [HttpGet("types/by-tier/{tier}")]
        public async Task<ActionResult<IEnumerable<CrewTypeDto>>> GetCrewTypesByTier(int tier)
        {
            try
            {
                if (tier < 1 || tier > 5)
                {
                    return BadRequest("Tier must be between 1 and 5");
                }

                var crewTypes = await _crewService.GetCrewTypesByTierAsync(tier);
                return Ok(crewTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew types for tier {Tier}", tier);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// ID'ye göre crew tipini getirir
        /// </summary>
        /// <param name="id">Crew type ID'si</param>
        /// <returns>Belirli crew tipi</returns>
        [HttpGet("types/{id}")]
        public async Task<ActionResult<CrewTypeDto>> GetCrewTypeById(int id)
        {
            try
            {
                var crewType = await _crewService.GetCrewTypeByIdAsync(id);
                
                if (crewType == null)
                {
                    return NotFound($"Crew type with ID {id} not found");
                }

                return Ok(crewType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew type with ID {Id}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Code'a göre crew tipini getirir
        /// </summary>
        /// <param name="code">Crew type code'u</param>
        /// <returns>Belirli crew tipi</returns>
        [HttpGet("types/by-code/{code}")]
        public async Task<ActionResult<CrewTypeDto>> GetCrewTypeByCode(int code)
        {
            try
            {
                var crewType = await _crewService.GetCrewTypeByCodeAsync(code);
                
                if (crewType == null)
                {
                    return NotFound($"Crew type with code {code} not found");
                }

                return Ok(crewType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew type with code {Code}", code);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region Ship Crew Inventory Endpoints

        /// <summary>
        /// Ship'in crew envanterini getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>Ship crew envanteri</returns>
        [HttpGet("inventory/{shipId}")]
        public async Task<ActionResult<IEnumerable<ShipCrewInventoryDto>>> GetShipCrewInventory(Guid shipId)
        {
            try
            {
                var inventory = await _crewService.GetShipCrewInventoryAsync(shipId);
                return Ok(inventory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew inventory for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Ship'in belirli role'deki crew'larını getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="role">Crew role'ü</param>
        /// <returns>Belirli role'deki crew'lar</returns>
        [HttpGet("inventory/{shipId}/by-role/{role}")]
        public async Task<ActionResult<IEnumerable<ShipCrewInventoryDto>>> GetShipCrewByRole(Guid shipId, CrewRole role)
        {
            try
            {
                var inventory = await _crewService.GetShipCrewByRoleAsync(shipId, role);
                return Ok(inventory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving crew inventory for ship {ShipId} and role {Role}", shipId, role);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Ship'e crew ekler
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="crewTypeId">Crew type ID'si</param>
        /// <param name="quantity">Eklenecek miktar</param>
        /// <returns>İşlem sonucu</returns>
        [HttpPost("inventory/{shipId}/add")]
        public async Task<ActionResult> AddCrewToShip(Guid shipId, [FromQuery] int crewTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than 0");
                }

                var result = await _crewService.AddCrewToShipAsync(shipId, crewTypeId, quantity);
                
                if (!result)
                {
                    return BadRequest("Failed to add crew to ship");
                }

                return Ok(new { message = "Crew added successfully", shipId, crewTypeId, quantity });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding crew to ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Ship'ten crew kaldırır
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="crewTypeId">Crew type ID'si</param>
        /// <param name="quantity">Kaldırılacak miktar</param>
        /// <returns>İşlem sonucu</returns>
        [HttpDelete("inventory/{shipId}/remove")]
        public async Task<ActionResult> RemoveCrewFromShip(Guid shipId, [FromQuery] int crewTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than 0");
                }

                var result = await _crewService.RemoveCrewFromShipAsync(shipId, crewTypeId, quantity);
                
                if (!result)
                {
                    return BadRequest("Failed to remove crew from ship");
                }

                return Ok(new { message = "Crew removed successfully", shipId, crewTypeId, quantity });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing crew from ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Ship'in tüm crew envanterini temizler
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>İşlem sonucu</returns>
        [HttpDelete("inventory/{shipId}/clear")]
        public async Task<ActionResult> ClearShipCrewInventory(Guid shipId)
        {
            try
            {
                var result = await _crewService.ClearShipCrewInventoryAsync(shipId);
                
                if (!result)
                {
                    return BadRequest("Failed to clear crew inventory");
                }

                return Ok(new { message = "Crew inventory cleared successfully", shipId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing crew inventory for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region Health Check Endpoints

        /// <summary>
        /// Crew sisteminin sağlık kontrolü
        /// </summary>
        /// <returns>Sistem durumu</returns>
        [HttpGet("health")]
        public ActionResult GetHealth()
        {
            return Ok(new 
            { 
                status = "healthy", 
                timestamp = DateTime.UtcNow,
                service = "CrewService",
                version = "1.0.0"
            });
        }

        #endregion
    }
} 