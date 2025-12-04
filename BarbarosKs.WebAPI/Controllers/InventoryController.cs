using Microsoft.AspNetCore.Mvc;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;


namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/inventory")]
public class InventoryController(IInventoryService inventoryService) : ControllerBase
{
    [HttpPost("add")]
    public async Task<IActionResult> AddItem([FromBody] AddItemRequestDto request)
    {
        var process = new AddItemProcess
        {
            ShipId = request.ShipId,
            ItemCode = request.ItemCode,
            Quantity = request.Quantity,
            Source = request.Source,
            Reason = request.Reason
        };

        var result = await inventoryService.AddItemDetailed(process);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

}