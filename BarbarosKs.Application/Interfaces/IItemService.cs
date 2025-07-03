using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Item yönetimi için service interface'i
    /// </summary>
    public interface IItemService
    {
        /// <summary>
        /// Yeni bir item oluşturur
        /// </summary>
        /// <param name="request">Item oluşturma isteği</param>
        /// <returns>Oluşturulan item DTO'su</returns>
        Task<ItemDto?> CreateItemAsync(CreateItemRequestDto request);

        /// <summary>
        /// ID'ye göre item getirir
        /// </summary>
        /// <param name="itemId">Item ID'si</param>
        /// <returns>Item DTO'su veya null</returns>
        Task<ItemDto?> GetItemByIdAsync(int itemId);

        /// <summary>
        /// Tüm itemları getirir (sayfalama ile)
        /// </summary>
        /// <param name="page">Sayfa numarası (1'den başlar)</param>
        /// <param name="pageSize">Sayfa boyutu</param>
        /// <returns>Item listesi</returns>
        Task<IEnumerable<ItemDto>> GetAllItemsAsync(int page = 1, int pageSize = 50);

        /// <summary>
        /// Item tipine göre itemları getirir
        /// </summary>
        /// <param name="itemType">Item tipi</param>
        /// <returns>Item listesi</returns>
        Task<IEnumerable<ItemDto>> GetItemsByTypeAsync(Shared.Enums.ItemType itemType);

        /// <summary>
        /// Item adına göre arama yapar
        /// </summary>
        /// <param name="searchTerm">Arama terimi</param>
        /// <returns>Eşleşen item listesi</returns>
        Task<IEnumerable<ItemDto>> SearchItemsAsync(string searchTerm);

        /// <summary>
        /// Item bilgilerini günceller
        /// </summary>
        /// <param name="itemId">Item ID'si</param>
        /// <param name="request">Güncelleme isteği</param>
        /// <returns>Güncellenen item DTO'su</returns>
        Task<ItemDto?> UpdateItemAsync(int itemId, CreateItemRequestDto request);

        /// <summary>
        /// Item'ı siler (soft delete)
        /// </summary>
        /// <param name="itemId">Item ID'si</param>
        /// <returns>Silme işlemi başarılı mı</returns>
        Task<bool> DeleteItemAsync(int itemId);

        /// <summary>
        /// Cannonball tipindeki itemları getirir (hasar sisteminde kullanmak için)
        /// </summary>
        /// <returns>Cannonball item listesi</returns>
        Task<IEnumerable<ItemDto>> GetCannonballsAsync();

        /// <summary>
        /// Belirli bir player'ın sahip olduğu itemları getirir
        /// </summary>
        /// <param name="playerId">Player ID'si</param>
        /// <returns>Player'ın inventory'sindeki item listesi</returns>
        Task<IEnumerable<InventoryItemDto>> GetPlayerItemsAsync(int playerId);

        /// <summary>
        /// Ship'in sahip olduğu cannonball'ları getirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <returns>Ship'in inventory'sindeki cannonball listesi</returns>
        Task<IEnumerable<InventoryItemDto>> GetShipCannonballsAsync(Guid shipId);

        /// <summary>
        /// Ship'e cannonball ekler (satın alma veya loot için)
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="cannonballItemId">Cannonball Item ID'si</param>
        /// <param name="quantity">Eklenecek miktar</param>
        /// <returns>Ekleme işlemi başarılı mı</returns>
        Task<bool> AddCannonballToShipAsync(Guid shipId, int cannonballItemId, int quantity);

        /// <summary>
        /// Ship'in aktif cannonball tipini değiştirir
        /// </summary>
        /// <param name="shipId">Ship ID'si</param>
        /// <param name="cannonballTypeCode">Cannonball item code'u</param>
        /// <returns>Değiştirme işlemi başarılı mı</returns>
        Task<bool> SetActiveCannonballAsync(Guid shipId, int cannonballTypeCode);
    }
} 