using BarbarosKs.Application.Interfaces;
using BarbarosKs.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/sync")]
[Authorize(Policy = "IsServer")] // Sadece S2S Auth ile erişilebilir
public class SyncController(
    ISyncService syncService,
    ILogger<SyncController> logger) : ControllerBase
{
    [HttpPost("batch")]
    public async Task<IActionResult> BatchSync([FromBody] BatchSyncRequestDto request)
    {
        try
        {
            var count = await syncService.ProcessBatchSyncAsync(request);
            return Ok(new { processed = count, message = "Batch sync completed successfully" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error executing batch sync");
            return StatusCode(500, "Internal server error during sync");
        }
    }
}
