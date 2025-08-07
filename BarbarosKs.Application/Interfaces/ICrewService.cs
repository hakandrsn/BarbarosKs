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

        #region Active Crew Management (Slot System)

        /// <summary>
        /// Ship'in aktif crew'larını getirir (her role'den 1 tane)
        /// </summary>
        Task<Dictionary<CrewRole, CrewDto?>> GetActiveCrewSlotsAsync(Guid shipId);

        /// <summary>
        /// Belirli role slot'ına crew atar
        /// </summary>
        Task<bool> AssignCrewToSlotAsync(Guid shipId, CrewRole role, int crewTypeId);

        /// <summary>
        /// Belirli role slot'ından crew'u kaldırır
        /// </summary>
        Task<bool> UnassignCrewFromSlotAsync(Guid shipId, CrewRole role);

        /// <summary>
        /// Tüm crew slot'larını temizler
        /// </summary>
        Task<bool> ClearAllCrewSlotsAsync(Guid shipId);

        /// <summary>
        /// Ship'in aktif crew bonuslarını hesaplar
        /// </summary>
        Task<Shared.DTOs.CrewDto> GetTotalCrewBonusesAsync(Guid shipId);

        #endregion

        #region Crew Hire System

        /// <summary>
        /// Crew işe alma (oyuncu crew satın alır)
        /// </summary>
        Task<bool> HireCrewAsync(Guid shipId, HireCrewRequestDto request);

        /// <summary>
        /// Crew işe alma maliyetini hesaplar
        /// </summary>
        Task<int> CalculateHireCostAsync(int crewTypeId, int quantity = 1);

        /// <summary>
        /// Crew'u işten çıkarma (satış)
        /// </summary>
        Task<bool> FireCrewAsync(Guid shipId, int crewTypeId, int quantity = 1);

        /// <summary>
        /// Crew satış fiyatını hesaplar
        /// </summary>
        Task<int> CalculateFireValueAsync(int crewTypeId, int quantity = 1);

        #endregion

        #region GameServer Support

        /// <summary>
        /// Ship'in savaşta kullanabileceği crew'ları getirir
        /// </summary>
        Task<IEnumerable<CrewDto>> GetCombatReadyCrewAsync(Guid shipId);

        /// <summary>
        /// Ship'in toplam crew kapasitesini kontrol eder
        /// </summary>
        Task<bool> CanHireMoreCrewAsync(Guid shipId, int additionalCrew = 1);

        /// <summary>
        /// Ship'in crew'larının toplam maaşını hesaplar
        /// </summary>
        Task<int> CalculateTotalMonthlySalaryAsync(Guid shipId);

        #endregion
    }
} 