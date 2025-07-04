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
    public class CrewController : ControllerBase
    {
        private readonly ICrewService _crewService;
        private readonly ILogger<CrewController> _logger;

        public CrewController(ICrewService crewService, ILogger<CrewController> logger)
        {
            _crewService = crewService ?? throw new ArgumentNullException(nameof(crewService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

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

        #region Active Crew Slot Endpoints

        /// <summary>
        /// Ship'in aktif crew slot'larını getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>Aktif crew slot'ları</returns>
        [HttpGet("slots/{shipId}")]
        public async Task<ActionResult<Dictionary<CrewRole, ShipCrewDto?>>> GetActiveCrewSlots(Guid shipId)
        {
            try
            {
                var slots = await _crewService.GetActiveCrewSlotsAsync(shipId);
                return Ok(slots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving active crew slots for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Belirli role slot'ına crew atar
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="role">Crew role'ü</param>
        /// <param name="crewTypeId">Crew type ID'si</param>
        /// <returns>İşlem sonucu</returns>
        [HttpPost("slots/{shipId}/assign")]
        public async Task<ActionResult> AssignCrewToSlot(Guid shipId, [FromQuery] CrewRole role, [FromQuery] int crewTypeId)
        {
            try
            {
                var result = await _crewService.AssignCrewToSlotAsync(shipId, role, crewTypeId);
                
                if (!result)
                {
                    return BadRequest("Failed to assign crew to slot");
                }

                return Ok(new { message = "Crew assigned to slot successfully", shipId, role, crewTypeId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning crew to slot for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Belirli role slot'ından crew'u kaldırır
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="role">Crew role'ü</param>
        /// <returns>İşlem sonucu</returns>
        [HttpDelete("slots/{shipId}/unassign")]
        public async Task<ActionResult> UnassignCrewFromSlot(Guid shipId, [FromQuery] CrewRole role)
        {
            try
            {
                var result = await _crewService.UnassignCrewFromSlotAsync(shipId, role);
                
                if (!result)
                {
                    return BadRequest("Failed to unassign crew from slot");
                }

                return Ok(new { message = "Crew unassigned from slot successfully", shipId, role });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unassigning crew from slot for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Tüm crew slot'larını temizler
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>İşlem sonucu</returns>
        [HttpDelete("slots/{shipId}/clear")]
        public async Task<ActionResult> ClearAllCrewSlots(Guid shipId)
        {
            try
            {
                var result = await _crewService.ClearAllCrewSlotsAsync(shipId);
                
                if (!result)
                {
                    return BadRequest("Failed to clear crew slots");
                }

                return Ok(new { message = "All crew slots cleared successfully", shipId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing crew slots for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region Crew Bonus Endpoints

        /// <summary>
        /// Ship'in toplam crew bonuslarını getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>Toplam crew bonusları</returns>
        [HttpGet("bonuses/{shipId}")]
        public async Task<ActionResult<CrewDto>> GetTotalCrewBonuses(Guid shipId)
        {
            try
            {
                var bonuses = await _crewService.GetTotalCrewBonusesAsync(shipId);
                return Ok(bonuses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating crew bonuses for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Ship'in toplam aylık maaş maliyetini getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>Toplam aylık maaş</returns>
        [HttpGet("salary/{shipId}")]
        public async Task<ActionResult<int>> GetTotalMonthlySalary(Guid shipId)
        {
            try
            {
                var salary = await _crewService.CalculateTotalMonthlySalaryAsync(shipId);
                return Ok(salary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating total monthly salary for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region Crew Hire/Fire Endpoints

        /// <summary>
        /// Crew işe alır
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="request">İşe alma isteği</param>
        /// <returns>İşlem sonucu</returns>
        [HttpPost("hire/{shipId}")]
        public async Task<ActionResult> HireCrew(Guid shipId, [FromBody] HireCrewRequestDto request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("Invalid request data");
                }

                if (request.Quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than 0");
                }

                var result = await _crewService.HireCrewAsync(shipId, request);
                
                if (!result)
                {
                    return BadRequest("Failed to hire crew");
                }

                return Ok(new { message = "Crew hired successfully", shipId, request.CrewTypeId, request.Quantity });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error hiring crew for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Crew işten çıkarır
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="crewTypeId">Crew type ID'si</param>
        /// <param name="quantity">Çıkarılacak miktar</param>
        /// <returns>İşlem sonucu</returns>
        [HttpDelete("fire/{shipId}")]
        public async Task<ActionResult> FireCrew(Guid shipId, [FromQuery] int crewTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than 0");
                }

                var result = await _crewService.FireCrewAsync(shipId, crewTypeId, quantity);
                
                if (!result)
                {
                    return BadRequest("Failed to fire crew");
                }

                return Ok(new { message = "Crew fired successfully", shipId, crewTypeId, quantity });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error firing crew from ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Crew işe alma maliyetini hesaplar
        /// </summary>
        /// <param name="crewTypeId">Crew type ID'si</param>
        /// <param name="quantity">Miktar</param>
        /// <returns>İşe alma maliyeti</returns>
        [HttpGet("hire-cost/{crewTypeId}")]
        public async Task<ActionResult<int>> CalculateHireCost(int crewTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than 0");
                }

                var cost = await _crewService.CalculateHireCostAsync(crewTypeId, quantity);
                return Ok(cost);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating hire cost for crew type {CrewTypeId}", crewTypeId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Crew işten çıkarma değerini hesaplar
        /// </summary>
        /// <param name="crewTypeId">Crew type ID'si</param>
        /// <param name="quantity">Miktar</param>
        /// <returns>İşten çıkarma değeri</returns>
        [HttpGet("fire-value/{crewTypeId}")]
        public async Task<ActionResult<int>> CalculateFireValue(int crewTypeId, [FromQuery] int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than 0");
                }

                var value = await _crewService.CalculateFireValueAsync(crewTypeId, quantity);
                return Ok(value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating fire value for crew type {CrewTypeId}", crewTypeId);
                return StatusCode(500, "Internal server error");
            }
        }

        #endregion

        #region GameServer Support Endpoints

        /// <summary>
        /// Ship'in savaşa hazır crew'larını getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>Savaşa hazır crew'lar</returns>
        [HttpGet("combat-ready/{shipId}")]
        public async Task<ActionResult<IEnumerable<ShipCrewDto>>> GetCombatReadyCrew(Guid shipId)
        {
            try
            {
                var crew = await _crewService.GetCombatReadyCrewAsync(shipId);
                return Ok(crew);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving combat ready crew for ship {ShipId}", shipId);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Ship'in daha fazla crew kiralayıp kiralayamayacağını kontrol eder
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="additionalCrew">Ek crew sayısı</param>
        /// <returns>Kiralama yapılabilir mi?</returns>
        [HttpGet("can-hire/{shipId}")]
        public async Task<ActionResult<bool>> CanHireMoreCrew(Guid shipId, [FromQuery] int additionalCrew = 1)
        {
            try
            {
                if (additionalCrew <= 0)
                {
                    return BadRequest("Additional crew count must be greater than 0");
                }

                var canHire = await _crewService.CanHireMoreCrewAsync(shipId, additionalCrew);
                return Ok(canHire);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking crew capacity for ship {ShipId}", shipId);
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