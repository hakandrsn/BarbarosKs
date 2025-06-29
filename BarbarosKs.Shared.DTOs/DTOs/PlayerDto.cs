using System;
using System.Collections.Generic;

namespace BarbarosKs.core.DTOs
{
// DTO: Asla şifre gibi hassas verileri dışarı sızdırmayız.
    public class PlayerDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; }
        public string? AvatarUrl { get; set; }

        // Seviye bilgileri
        public int Level { get; set; }
        public int Experience { get; set; }
        public int RequiredExperienceForNextLevel { get; set; }
        public int ExperiencePercentage { get; set; } // Yüzde olarak seviye ilerleme durumu

        // Para birimleri
        public int Pearls { get; set; }
        public int Artifacts { get; set; }

        // İstatistikler
        public int Victories { get; set; }
        public int Defeats { get; set; }
        public int TotalBattles { get; set; }
        public float WinRatio { get; set; }
        public int QuestsCompleted { get; set; }

        // Durum
        public bool IsOnline { get; set; }
        public DateTime LastActivity { get; set; }
        public string? LastKnownLocation { get; set; }
        public string? StatusMessage { get; set; }

        // Gemiler
        public List<ShipSummaryDto> Ships { get; set; } = new List<ShipSummaryDto>();
        public ShipSummaryDto? ActiveShip { get; set; }

        // Başarılar
        public int TotalAchievements { get; set; }
        public List<AchievementDto>? RecentAchievements { get; set; }

        // Arkadaşlar
        public int FriendCount { get; set; }
        public int PendingFriendRequests { get; set; }
    }
    /// <summary>
    /// Karakter/Gemi seçim ekranı için gerekli olan tüm veriyi bir arada tutar.
    /// </summary>
    public class CharacterSelectionDto
    {
        public PlayerDto PlayerProfile { get; set; } = new PlayerDto();
        public List<ShipSummaryDto> Ships { get; set; } = new List<ShipSummaryDto>();
    }
}