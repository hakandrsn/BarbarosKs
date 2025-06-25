using BarbarosKs.core.DTOs;
using BarbarosKs.core.Services;
using BarbarosKs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // Tüm metodlar için yetkilendirme gerektirir
public class PlayersController : ControllerBase
{
    private readonly GameDbContext _context;
    private readonly IAuthService _authService;
    private readonly ITokenService _tokenService;
    private readonly ILogger<PlayersController> _logger;

    public PlayersController(
        GameDbContext context,
        IAuthService authService,
        ITokenService tokenService,
        ILogger<PlayersController> logger)
    {
        _context = context;
        _authService = authService;
        _tokenService = tokenService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<AccountDto>> GetPlayerById(Guid id)
    {
        // Kullanıcının kendi bilgilerini mi yoksa başka bir kullanıcının bilgilerini mi istediğini kontrol et
        var currentUserId = User.FindFirst("uid")?.Value;
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { message = "Kimlik doğrulama başarısız." });
        }

        // Oyuncuyu bul
        var player = await _context.Account.FindAsync(id);
        if (player == null)
        {
            return NotFound(new { message = "Oyuncu bulunamadı." });
        }

        // Entity'i DTO'ya map'le
        var playerDto = new AccountDto
        {
            Id = player.Id,
            Email = player.Email,
            CreatedAt = player.CreatedAt,
            LastLoginAt = player.LastLoginDate
        };

        return Ok(playerDto);
    }

    [HttpGet("ships")]
    public async Task<IActionResult> GetPlayerShips()
    {
        try
        {
            // Mevcut kullanıcının ID'sini al
            var currentUserId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Unauthorized(new { message = "Kimlik doğrulama başarısız." });
            }

            // Kullanıcının gemilerini getir
            var playerShips = await _context.Ships
                .Where(s => s.PlayerId == Guid.Parse(currentUserId))
                .ToListAsync();

            // Gemileri DTO'ya dönüştür
            var shipDtos = playerShips.Select(s => new ShipSummaryDto
            {
                Id = s.Id,
                Name = s.Name,
                Level = s.Level,
                IsActive = s.IsActive,
                CurrentPosition = s.CurrentPosition,
                IsInCombat = s.IsInCombat,
                HullPercentage = (int)((s.CurrentHullDurability / s.BaseHullDurability) * 100),
                Gold = s.Gold
            }).ToList();

            return Ok(shipDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Oyuncu gemileri alınırken hata oluştu.");
            return StatusCode(500, new { message = "Oyuncu gemileri alınırken bir hata oluştu." });
        }
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetPlayerProfile()
    {
        try
        {
            // Mevcut kullanıcının ID'sini al
            var currentUserId = User.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Unauthorized(new { message = "Kimlik doğrulama başarısız." });
            }

            // Kullanıcıyı getir
            var player = await _context.Account.FindAsync(Guid.Parse(currentUserId));
            if (player == null)
            {
                return NotFound(new { message = "Oyuncu bulunamadı." });
            }

            // Kullanıcının aktif gemisini getir
            var activeShip = await _context.Ships
                .FirstOrDefaultAsync(s => s.PlayerId == Guid.Parse(currentUserId) && s.IsActive);

            // Kullanıcı profilini DTO'ya dönüştür
            var profileDto = new AccountDto
            {
                Id = player.Id,
                Email = player.Email,
                CreatedAt = player.CreatedAt,
                LastLoginAt = player.LastLoginDate
            };

            return Ok(new
            {
                Profile = profileDto,
                ActiveShip = activeShip != null ? new ShipSummaryDto
                {
                    Id = activeShip.Id,
                    Name = activeShip.Name,
                    Level = activeShip.Level,
                    IsActive = activeShip.IsActive,
                    CurrentPosition = activeShip.CurrentPosition,
                    IsInCombat = activeShip.IsInCombat,
                    HullPercentage = (int)((activeShip.CurrentHullDurability / activeShip.BaseHullDurability) * 100),
                    Gold = activeShip.Gold
                } : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Oyuncu profili alınırken hata oluştu.");
            return StatusCode(500, new { message = "Oyuncu profili alınırken bir hata oluştu." });
        }
    }
}