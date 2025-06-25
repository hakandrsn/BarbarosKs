using BarbarosKs.core.DTOs;
using BarbarosKs.core.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlayersController : ControllerBase
{
    private readonly GameDbContext _context;
    // JWT ve Şifreleme servislerini buraya inject edeceksin (IAuthService, ITokenService)

    public PlayersController(GameDbContext context)
    {
        _context = context;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequestDto request)
    {
        // Kullanıcı adı zaten var mı kontrol et
        if (await _context.Players.AnyAsync(p => p.Username == request.Username))
        {
            return BadRequest("Bu kullanıcı adı zaten alınmış.");
        }

        // TODO: Şifreyi hash'le! Asla düz metin kaydetme. (örn: BCrypt.Net)
        var player = new Player
        {
            Username = request.Username,
            HashedPassword = request.Password // BURASI GÜVENLİ DEĞİL, HASH'LENMELİ
        };

        _context.Players.Add(player);
        await _context.SaveChangesAsync();

        // TODO: Giriş yap ve bir JWT token döndür.
        return StatusCode(201, "Kayıt başarılı.");
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PlayerDto>> GetPlayerById(Guid id)
    {
        var player = await _context.Players.FindAsync(id);
        if (player == null)
        {
            return NotFound();
        }

        // Entity'i DTO'ya map'le
        var playerDto = new PlayerDto
        {
            Id = player.Id,
            Username = player.Username,
            Level = player.Level,
            Experience = player.Experience
        };

        return Ok(playerDto);
    }
}