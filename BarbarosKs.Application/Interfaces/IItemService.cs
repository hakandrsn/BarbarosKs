using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2DTOs;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Application.Interfaces
{
    public interface IItemService
    {
        /// <summary>
        /// Tüm aktif itemları getirir.
        /// </summary>
        Task<IEnumerable<ItemDto>> GetAllItemsAsync();

        /// <summary>
        /// Belirli bir türdeki itemları getirir (Örn: Sadece Gülleler).
        /// </summary>
        Task<IEnumerable<ItemDto>> GetItemsByTypeAsync(ItemType type);

        /// <summary>
        /// Tek bir item detayını getirir.
        /// </summary>
        Task<ItemDto?> GetItemByCodeAsync(int code);
    }
}