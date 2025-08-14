using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Oyuncu karakteri account'dan oyuna giriş yapana kadar ki tüm işlemler
    /// Karakter eylemleri
    /// </summary>
    public interface IPlayerService
    {
        Task<List<PlayerShipListDto>> GetShipsForAccountAsync(Guid accountId);
        Task<ShipDetailDto?> GetShipDetailsAsync(Guid accountId, Guid shipId);
        Task<Ship?> SetActiveShipAsync(Guid accountId, Guid shipId);
        Task<ShipDetailDto?> GetShipDetailsByIdAsync(Guid shipId);
        Task<int> GetShipCountAsync(Guid accountId);

        Task<ShipDetailDto?> CreateShipAsync(CreateShipRequestDto createShipRequestDto, Guid accountId);

        // Respawn işlemi Manager'a taşındı
    }
}