using BarbarosKs.core.DTOs;

namespace BarbarosKs.Application.Interfaces
{
    public interface IPlayerService
    {
        // Bir oyuncunun tüm profilini ve sahip olduğu gemileri tek seferde getirir.
        Task<CharacterSelectionDto?> GetCharacterSelectionDataAsync(Guid accountId);
    }
}