// --- Dosya: PlayerDtos.cs ---

using System;


namespace BarbarosKs.Shared.DTOs
{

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