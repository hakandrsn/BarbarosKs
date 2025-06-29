// --- Dosya: PlayerDtos.cs ---

using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs.DTOs
{
    /// <summary>
    /// Gemi seçim ekranı ve oyun lobisi için gerekli olan tüm veriyi bir arada tutan ana DTO.
    /// </summary>
    public class CharacterSelectionDto
    {
        public PlayerProfileDto PlayerProfile { get; set; } = new PlayerProfileDto();
        public List<ShipSummaryDto> Ships { get; set; } = new List<ShipSummaryDto>();
    }

    /// <summary>
    /// Bir oyuncunun, gemilerinden bağımsız, genel profilini temsil eder.
    /// Hesap genelindeki para birimleri, sosyal bilgiler gibi verileri içerir.
    /// </summary>
    public class PlayerProfileDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string? StatusMessage { get; set; }

        // Hesap genelindeki para birimleri
        public int Pearls { get; set; }
        public int Artifacts { get; set; }
    }
}