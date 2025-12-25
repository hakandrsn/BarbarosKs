using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2DTOs;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/gamedata")] // Unity'deki GameDataApiService ile uyumlu route
    public class ItemController(IItemService itemService) : ControllerBase
    {
        /// <summary>
        /// Tüm oyun eşyalarını getirir.
        /// </summary>
        [HttpGet("items")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetAllItems()
        {
            var items = await itemService.GetAllItemsAsync();
            return Ok(items);
        }

        /// <summary>
        /// Sadece gülleleri getirir.
        /// Unity: await GetAsync<List<ItemDto>>("/api/gamedata/cannonballs");
        /// </summary>
        [HttpGet("cannonballs")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetCannonballs()
        {
            var items = await itemService.GetItemsByTypeAsync(ItemType.Cannonball);
            return Ok(items);
        }

        /// <summary>
        /// Sadece kozmetikleri (skinleri) getirir.
        /// </summary>
        [HttpGet("cosmetics")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetCosmetics()
        {
            var items = await itemService.GetItemsByTypeAsync(ItemType.Cosmetic);
            return Ok(items);
        }
    }
}