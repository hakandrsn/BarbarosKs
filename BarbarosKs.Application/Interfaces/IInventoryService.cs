using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.player;

namespace BarbarosKs.Application.Interfaces;

public interface IInventoryService
{
    /// <summary>
    /// Bir gemiye ait envanterdeki tümöm itemları getirir
    /// Dönüş methodu güncellenmeli!
    /// </summary>
    /// <param name="shipId"></param>
    /// <returns></returns>
    Task<List<InventoryItem>> GetItems(Guid shipId);

    Task<InventoryItem> GetItem(Guid shipId, int itemCode);

    /// <summary>
    /// Envantere bir item eklenmeli
    /// başarılı olursa o enventer item gödnerilmeli
    /// </summary>
    /// <param name="shipId"></param>
    /// <param name="itemId"></param>
    /// <returns></returns>
    Task<AddItemResponseDto> AddItemDetailed(AddItemProcess addItem);
    Task RemoveItem(InventoryProcess process);
    Task MoveItem(InventoryProcess process);
    Task UseItem(InventoryProcess process);
}