using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Crew sistemi yönetimi için service interface'i
    /// GameServer ve WebAPI'da kullanılabilir
    /// </summary>
    public interface ICrewService
    {
        #region CrewType Management

        /// <summary>
        /// Tüm crew tiplerini getirir
        /// </summary>
        Task<IEnumerable<CrewTypeDto>> GetAllCrewTypesAsync();

        /// <summary>
        /// Aktif crew tiplerini getirir
        /// </summary>
        Task<IEnumerable<CrewTypeDto>> GetActiveCrewTypesAsync();

        /// <summary>
        /// Belirli role'e göre crew tiplerini getirir
        /// </summary>
        Task<IEnumerable<CrewTypeDto>> GetCrewTypesByRoleAsync(CrewRole role);

        /// <summary>
        /// Belirli tier'e göre crew tiplerini getirir
        /// </summary>
        Task<IEnumerable<CrewTypeDto>> GetCrewTypesByTierAsync(int tier);

        /// <summary>
        /// ID'ye göre crew tipi getirir
        /// </summary>
        Task<CrewTypeDto?> GetCrewTypeByIdAsync(int id);

        /// <summary>
        /// Code'a göre crew tipi getirir
        /// </summary>
        Task<CrewTypeDto?> GetCrewTypeByCodeAsync(int code);

        #endregion

        #region Ship Crew Inventory Management

        /// <summary>
        /// Ship'in crew envanterini getirir
        /// </summary>
        Task<IEnumerable<ShipCrewInventoryDto>> GetShipCrewInventoryAsync(Guid shipId);

        /// <summary>
        /// Ship'in belirli role'deki crew'larını getirir
        /// </summary>
        Task<IEnumerable<ShipCrewInventoryDto>> GetShipCrewByRoleAsync(Guid shipId, CrewRole role);

        /// <summary>
        /// Ship'e crew ekler (işe alma)
        /// </summary>
        Task<bool> AddCrewToShipAsync(Guid shipId, int crewTypeId, int quantity = 1);

        /// <summary>
        /// Ship'in belirli bir crew tipini siler
        /// </summary>
        Task<bool> RemoveCrewFromShipAsync(Guid shipId, int crewTypeId, int quantity = 1);

        /// <summary>
        /// Ship'in crew inventory'sini temizler
        /// </summary>
        Task<bool> ClearShipCrewInventoryAsync(Guid shipId);

        #endregion

    }
} 