using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs.player;
using BarbarosKs.Shared.DTOs.stats;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Item ile ilgili işlemleri tanımlar
    /// </summary>
    public interface IItemService
    {
        /// <summary>
        /// Item'ı Code ile getirir
        /// </summary>
        /// <param name="itemCode">Item code</param>
        /// <returns>Item entity'si</returns>
        Task<Item?> GetItemByCodeAsync(int itemCode);

        /// <summary>
        /// Ship'in equipment bonuslarını hesaplar
        /// </summary>
        /// <param name="shipId">Ship ID</param>
        /// <returns>Stats bonusları</returns>
        Task<StatsBonusDto> GetShipEquipmentBonusesAsync(Guid shipId);

        /// <summary>
        /// Ship'in inventory item'larını getirir
        /// </summary>
        /// <param name="shipId">Ship ID</param>
        /// <returns>Inventory item listesi</returns>
        Task<IEnumerable<InventoryItemDto>> GetShipInventoryItemsAsync(Guid shipId);

        /// <summary>
        /// Ship'e item ekler
        /// </summary>
        /// <param name="shipId">Ship ID</param>
        /// <param name="itemCode">Item code</param>
        /// <param name="quantity">Miktar</param>
        /// <returns>İşlem başarılı mı</returns>
        Task<bool> AddItemToShipAsync(Guid shipId, int itemCode, int quantity = 1);

        /// <summary>
        /// Ship'ten item çıkarır
        /// </summary>
        /// <param name="shipId">Ship ID</param>
        /// <param name="itemCode">Item code</param>
        /// <param name="quantity">Miktar</param>
        /// <returns>İşlem başarılı mı</returns>
        Task<bool> RemoveItemFromShipAsync(Guid shipId, int itemCode, int quantity = 1);
    }
} 