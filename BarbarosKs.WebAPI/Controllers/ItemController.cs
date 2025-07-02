using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace BarbarosKs.WebAPI.Controllers
{
    /// <summary>
    /// Item yönetimi için Web API Controller
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ItemController : ControllerBase
    {
        private readonly IItemService _itemService;
        private readonly ILogger<ItemController> _logger;

        public ItemController(IItemService itemService, ILogger<ItemController> logger)
        {
            _itemService = itemService;
            _logger = logger;
        }

        /// <summary>
        /// Yeni bir item oluşturur
        /// </summary>
        /// <param name="request">Item oluşturma isteği</param>
        /// <returns>Oluşturulan item</returns>
        [HttpPost]
        public async Task<ActionResult<ItemDto>> CreateItem([FromBody] CreateItemRequestDto request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var createdItem = await _itemService.CreateItemAsync(request);

                if (createdItem == null)
                {
                    return StatusCode(500, new { Message = "Item oluşturulamadı." });
                }

                _logger.LogInformation("Yeni item oluşturuldu: {ItemName} (ID: {ItemId})", 
                    createdItem.Name, createdItem.Id);

                return CreatedAtAction(
                    nameof(GetItemById), 
                    new { id = createdItem.Id }, 
                    createdItem);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Item oluşturma hatası: {Error}", ex.Message);
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item oluşturma sırasında beklenmedik hata");
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// ID'ye göre item getirir
        /// </summary>
        /// <param name="id">Item ID'si</param>
        /// <returns>Item bilgileri</returns>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ItemDto>> GetItemById(int id)
        {
            try
            {
                var item = await _itemService.GetItemByIdAsync(id);

                if (item == null)
                {
                    return NotFound(new { Message = $"ID {id} ile item bulunamadı." });
                }

                return Ok(item);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item getirme sırasında hata (ID: {ItemId})", id);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Tüm itemları getirir (sayfalama ile)
        /// </summary>
        /// <param name="page">Sayfa numarası (default: 1)</param>
        /// <param name="pageSize">Sayfa boyutu (default: 50, max: 100)</param>
        /// <returns>Item listesi</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetAllItems(
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 50)
        {
            try
            {
                // Validation
                if (page < 1) page = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 50;

                var items = await _itemService.GetAllItemsAsync(page, pageSize);

                return Ok(new 
                { 
                    Page = page,
                    PageSize = pageSize,
                    Items = items 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item listesi getirme sırasında hata");
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Item tipine göre itemları getirir
        /// </summary>
        /// <param name="type">Item tipi</param>
        /// <returns>Belirtilen tipteki item listesi</returns>
        [HttpGet("type/{type}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetItemsByType(ItemType type)
        {
            try
            {
                var items = await _itemService.GetItemsByTypeAsync(type);

                return Ok(new 
                { 
                    Type = type.ToString(),
                    Items = items 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item tipi ile getirme sırasında hata (Type: {ItemType})", type);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Cannonball tipindeki itemları getirir (hasar sistemi için)
        /// </summary>
        /// <returns>Cannonball item listesi</returns>
        [HttpGet("cannonballs")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetCannonballs()
        {
            try
            {
                var cannonballs = await _itemService.GetCannonballsAsync();

                return Ok(new 
                { 
                    Type = "Cannonball",
                    Count = cannonballs.Count(),
                    Items = cannonballs 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cannonball listesi getirme sırasında hata");
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Item adına göre arama yapar
        /// </summary>
        /// <param name="q">Arama terimi</param>
        /// <returns>Arama sonuçları</returns>
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> SearchItems(
            [FromQuery, Required] string q)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(q))
                {
                    return BadRequest(new { Message = "Arama terimi boş olamaz." });
                }

                var items = await _itemService.SearchItemsAsync(q);

                return Ok(new 
                { 
                    SearchTerm = q,
                    Count = items.Count(),
                    Items = items 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item arama sırasında hata (Term: {SearchTerm})", q);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Item bilgilerini günceller
        /// </summary>
        /// <param name="id">Item ID'si</param>
        /// <param name="request">Güncelleme isteği</param>
        /// <returns>Güncellenen item</returns>
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ItemDto>> UpdateItem(int id, [FromBody] CreateItemRequestDto request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var updatedItem = await _itemService.UpdateItemAsync(id, request);

                if (updatedItem == null)
                {
                    return NotFound(new { Message = $"ID {id} ile item bulunamadı." });
                }

                _logger.LogInformation("Item güncellendi: {ItemName} (ID: {ItemId})", 
                    updatedItem.Name, updatedItem.Id);

                return Ok(updatedItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item güncelleme sırasında hata (ID: {ItemId})", id);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Item'ı siler (soft delete)
        /// </summary>
        /// <param name="id">Item ID'si</param>
        /// <returns>Silme işlemi sonucu</returns>
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteItem(int id)
        {
            try
            {
                var success = await _itemService.DeleteItemAsync(id);

                if (!success)
                {
                    return NotFound(new { Message = $"ID {id} ile item bulunamadı." });
                }

                _logger.LogInformation("Item silindi (ID: {ItemId})", id);

                return Ok(new { Message = "Item başarıyla silindi.", Id = id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Item silme sırasında hata (ID: {ItemId})", id);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// Belirli bir player'ın sahip olduğu itemları getirir
        /// </summary>
        /// <param name="playerId">Player ID'si</param>
        /// <returns>Player'ın inventory'sindeki item listesi</returns>
        [HttpGet("player/{playerId:int}")]
        public async Task<ActionResult<IEnumerable<InventoryItemDto>>> GetPlayerItems(int playerId)
        {
            try
            {
                var items = await _itemService.GetPlayerItemsAsync(playerId);

                return Ok(new 
                { 
                    PlayerId = playerId,
                    Count = items.Count(),
                    Items = items 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Player item listesi getirme sırasında hata (PlayerId: {PlayerId})", playerId);
                return StatusCode(500, new { Message = "Sunucuda bir hata oluştu." });
            }
        }

        /// <summary>
        /// API durumunu kontrol eder
        /// </summary>
        /// <returns>API sağlık bilgisi</returns>
        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new 
            { 
                Status = "Healthy", 
                Service = "ItemService",
                Timestamp = DateTime.UtcNow,
                Version = "1.0.0"
            });
        }
    }
} 