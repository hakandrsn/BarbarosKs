using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Oyuncu karakteri account'dan oyuna giriş yapana kadar ki tüm işlemler
    /// Karakter eylemleri
    /// </summary>
    public interface IPlayerService
    {
        Task<List<PlayerShipListDto>> GetShipsForAccountAsync(Guid accountId);
        Task<ShipDataDto?> GetShipDetailsAsync(Guid accountId, Guid shipId);
        Task<Ship?> SetActiveShipAsync(Guid accountId, Guid shipId);
        Task<ShipDataDto?> GetShipDetailsByIdAsync(Guid shipId);
        Task<int> GetShipCountAsync(Guid accountId);

        Task<ShipDataDto?> CreateShipAsync(CreateShipRequestDto createShipRequestDto, Guid accountId);

        // Respawn işlemi Manager'a taşındı
    }
}