using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.V2DTOs;

namespace BarbarosKs.WebAPI.Controllers
{
    [ApiController]
    [Route("api/inventory")]
    public class InventoryController(IInventoryService inventoryService) : ControllerBase
    {
        /// <summary>
        /// Admin: Gemiye eşya/gülle ekler.
        /// </summary>
        [HttpPost("add-item")]
        public async Task<IActionResult> AddItemToShip([FromBody] AddItemToShipRequestDto request)
        {
            if (request.Quantity <= 0)
                return BadRequest("Miktar 0'dan büyük olmalı.");

            var addedAmount = await inventoryService.AddItemToShipAsync(request.ShipId, request.ItemCode, request.Quantity);

            if (addedAmount == 0)
            {
                return BadRequest("Eşya eklenemedi. Gemi bulunamadı, item kodu yanlış veya envanter dolu.");
            }

            if (addedAmount < request.Quantity)
            {
                return Ok(new 
                { 
                    Message = $"Kısmi ekleme yapıldı. Envanter doldu.", 
                    Requested = request.Quantity, 
                    Added = addedAmount 
                });
            }

            return Ok(new 
            { 
                Message = "Eşya başarıyla eklendi.", 
                ItemCode = request.ItemCode, 
                AddedQuantity = addedAmount 
            });
        }
    }
}