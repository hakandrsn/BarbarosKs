using BarbarosKs.Shared.DTOs;
using BarbarosKs.Domain.ValueObjects;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Cannonball sistemi yönetimi için service interface'i
    /// </summary>
    public interface ICannonballService
    {
        #region CannonballType Management

        /// <summary>
        /// Tüm cannonball tiplerini getirir
        /// </summary>
        Task<IEnumerable<CannonballTypeDto>> GetAllCannonballTypesAsync();

        /// <summary>
        /// Aktif cannonball tiplerini getirir
        /// </summary>
        Task<IEnumerable<CannonballTypeDto>> GetActiveCannonballTypesAsync();

        /// <summary>
        /// ID'ye göre cannonball tipi getirir
        /// </summary>
        Task<CannonballTypeDto?> GetCannonballTypeByIdAsync(int id);

        /// <summary>
        /// Yeni cannonball tipi oluşturur (Admin)
        /// </summary>
        Task<CannonballTypeDto?> CreateCannonballTypeAsync(CreateCannonballTypeRequestDto request);

        /// <summary>
        /// Cannonball tipini günceller (Admin)
        /// </summary>
        Task<CannonballTypeDto?> UpdateCannonballTypeAsync(int id, CreateCannonballTypeRequestDto request);

        /// <summary>
        /// Cannonball tipini siler (Admin)
        /// </summary>
        Task<bool> DeleteCannonballTypeAsync(int id);

        #endregion

        #region Ship Cannonball Inventory

        /// <summary>
        /// Ship'in cannonball envanterini getirir
        /// </summary>
        Task<IEnumerable<ShipCannonballInventoryDto>> GetShipCannonballInventoryAsync(Guid shipId);

        /// <summary>
        /// Ship'e cannonball ekler (satın alma)
        /// </summary>
        Task<bool> AddCannonballToShipAsync(Guid shipId, int cannonballTypeId, int quantity);

        /// <summary>
        /// Ship'in aktif cannonball tipini değiştirir
        /// </summary>
        Task<bool> SetActiveCannonballAsync(Guid shipId, int cannonballTypeId);

        /// <summary>
        /// Ship'in belirli bir cannonball tipini siler
        /// </summary>
        Task<bool> RemoveCannonballFromShipAsync(Guid shipId, int cannonballTypeId);

        /// <summary>
        /// Ship'in cannonball tüketimini işler (ateş etme)
        /// </summary>
        Task<bool> ConsumeCannonballAsync(Guid shipId);

        /// <summary>
        /// Ship'in cannonball miktarını günceller
        /// </summary>
        Task<bool> UpdateShipCannonballQuantityAsync(Guid shipId, int cannonballTypeId, int quantity);

        /// <summary>
        /// Cannonball bonuslarını getirir
        /// </summary>
        Task<CannonballBonuses> GetCannonballBonusesAsync(int cannonballTypeId);

        /// <summary>
        /// Ship'in aktif cannonball bonuslarını getirir
        /// </summary>
        Task<CannonballBonuses> GetShipCannonballBonusesAsync(Guid shipId);

        #endregion

        #region Purchase System

        /// <summary>
        /// Cannonball satın alma (oyuncu veya ship için)
        /// </summary>
        Task<bool> PurchaseCannonballAsync(Guid shipId, PurchaseCannonballRequestDto request);

        /// <summary>
        /// Cannonball satış fiyatını hesaplar
        /// </summary>
        Task<int> CalculatePurchaseCostAsync(int cannonballTypeId, int quantity);

        #endregion
    }
} 