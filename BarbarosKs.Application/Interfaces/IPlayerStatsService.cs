using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Oyuncu stat'larını yöneten service interface'i
    /// </summary>
    public interface IPlayerStatsService
    {
        /// <summary>
        /// Redis'ten oyuncu stat'larını hızlı okur (Oyun sırasında sürekli çağrılır)
        /// </summary>
        Task<PlayerCalculatedStatsDto?> GetCachedPlayerStats(Guid playerId, Guid shipId);

        /// <summary>
        /// Oyuncu logout olduğunda cache'i temizler
        /// </summary>
        Task InvalidatePlayerStats(Guid playerId, Guid shipId);

        /// <summary>
        /// Item değişiminde cache'i günceller (Equipment değiştiğinde çağrılır)
        /// </summary>
        Task InvalidateAndRecalculateStats(Guid playerId, Guid shipId);
    }
} 