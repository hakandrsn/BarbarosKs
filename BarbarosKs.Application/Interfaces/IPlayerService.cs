using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Oyuncu karakteri ve oyun dünyası ile ilgili veri operasyonlarını tanımlar.
    /// Metotlar, kimliği doğrulanmış bir kullanıcı adına çalışır.
    /// </summary>
    public interface IPlayerService
    {
        /// <summary>
        /// Belirtilen hesaba ait oyuncunun profilini ve sahip olduğu tüm gemilerin özet listesini getirir.
        /// </summary>
        /// <param name="accountId">Kullanıcının hesap ID'si.</param>
        /// <returns>Oyuncu profili ve gemi listesini içeren CharacterSelectionDto.</returns>
        Task<CharacterSelectionDto?> GetCharacterSelectionDataAsync(Guid accountId);


        /// <summary>
        /// Bir oyuncunun sahip olduğu belirli bir geminin tüm detaylarını getirir.
        /// (Envanter, mürettebat, detaylı istatistikler vb.)
        /// İhtiyaç anında ("on-demand") çağrılmak üzere tasarlanmıştır.
        /// </summary>
        /// <param name="accountId">İsteği yapan kullanıcının hesap ID'si (güvenlik için).</param>
        /// <param name="shipId">Detayları istenen geminin ID'si.</param>
        /// <returns>Gemiye ait tüm detayları içeren tam bir ShipDto.</returns>
        Task<Ship?> GetShipDetailsAsync(Guid accountId, Guid shipId);

        /// <summary>
        /// Oyuncunun oyuna giriş yapacağı aktif gemiyi ayarlar.
        /// Gemi seçim ekranında bir gemiye tıklandığında çağrılır.
        /// </summary>
        /// <param name="accountId">İsteği yapan kullanıcının hesap ID'si.</param>
        /// <param name="shipId">Aktif olarak ayarlanacak geminin ID'si.</param>
        /// <returns>İşlemin başarılı olup olmadığını belirten boolean.</returns>
        Task<bool> SetActiveShipAsync(Guid accountId, Guid shipId);

        Task <ShipDetailDto?> GetShipDetailsByIdAsync(Guid shipId);

 
    }
}