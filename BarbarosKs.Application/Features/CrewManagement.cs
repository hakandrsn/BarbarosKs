using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Application.Features
{
    /// <summary>
    /// Crew yönetimi için basit ama etkili feature'lar
    /// GameServer ve WebAPI'da kullanılabilir
    /// </summary>
    public static class CrewManagement
    {
        #region Request/Response DTOs

        /// <summary>
        /// Crew slot atama isteği
        /// </summary>
        public class AssignCrewSlotRequest
        {
            public Guid ShipId { get; set; }
            public CrewRole Role { get; set; }
            public int CrewTypeId { get; set; }
        }

        /// <summary>
        /// Crew slot atama sonucu
        /// </summary>
        public class AssignCrewSlotResponse
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public Dictionary<CrewRole, CrewDto?> UpdatedSlots { get; set; } = new();
        }

        /// <summary>
        /// Crew inventory görüntüleme isteği
        /// </summary>
        public class GetCrewInventoryRequest
        {
            public Guid ShipId { get; set; }
            public CrewRole? FilterByRole { get; set; }
            public int? FilterByTier { get; set; }
            public bool IncludeInactive { get; set; } = false;
        }

        /// <summary>
        /// Crew inventory görüntüleme sonucu
        /// </summary>
        public class GetCrewInventoryResponse
        {
            public bool Success { get; set; }
            public IEnumerable<ShipCrewInventoryDto> CrewInventory { get; set; } = new List<ShipCrewInventoryDto>();
            public Dictionary<CrewRole, CrewDto?> ActiveSlots { get; set; } = new();
            public Shared.DTOs.CrewDto TotalBonuses { get; set; } = new();
            public string Message { get; set; } = string.Empty;
        }

        /// <summary>
        /// Crew işe alma isteği
        /// </summary>
        public class HireCrewCommand
        {
            public Guid ShipId { get; set; }
            public int CrewTypeId { get; set; }
            public int Quantity { get; set; } = 1;
            public bool AutoAssignToSlot { get; set; } = false; // Otomatik slot'a ata
        }

        /// <summary>
        /// Crew işe alma sonucu
        /// </summary>
        public class HireCrewResponse
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public int TotalCost { get; set; }
            public int RemainingGold { get; set; }
            public ShipCrewInventoryDto? NewCrewInventory { get; set; }
            public bool WasAutoAssigned { get; set; } = false;
        }

        /// <summary>
        /// Crew değerlendirme isteği (GameServer için)
        /// </summary>
        public class EvaluateCrewForCombatRequest
        {
            public Guid ShipId { get; set; }
            public bool IncludePotentialBonuses { get; set; } = true; // Potansiyel bonusları dahil et
        }

        /// <summary>
        /// Crew değerlendirme sonucu (GameServer için)
        /// </summary>
        public class EvaluateCrewForCombatResponse
        {
            public bool Success { get; set; }
            public Shared.DTOs.CrewDto CurrentBonuses { get; set; } = new();
            public Dictionary<CrewRole, List<CrewTypeDto>> AvailableUpgrades { get; set; } = new();
            public int CombatReadiness { get; set; } = 0; // 0-100 arası
            public string[] Recommendations { get; set; } = Array.Empty<string>();
        }

        #endregion

        #region Validation Helpers

        /// <summary>
        /// Crew slot atamadan önce doğrulama yapar
        /// </summary>
        public static (bool IsValid, string ErrorMessage) ValidateCrewAssignment(
            CrewRole targetRole, 
            CrewTypeDto crewType,
            Dictionary<CrewRole, CrewDto?> currentSlots)
        {
            // Role uyumu kontrolü
            if (crewType.Role != targetRole)
            {
                return (false, $"Bu crew {crewType.RoleDisplayName} pozisyonunda çalışır, {targetRole} pozisyonunda değil.");
            }

            // Slot boş mu kontrolü
            if (currentSlots.ContainsKey(targetRole) && currentSlots[targetRole] != null)
            {
                return (false, $"{targetRole} pozisyonu zaten dolu. Önce mevcut crew'u çıkarın.");
            }

            return (true, string.Empty);
        }

        /// <summary>
        /// Crew işe alma öncesi doğrulama
        /// </summary>
        public static (bool IsValid, string ErrorMessage) ValidateCrewHiring(
            CrewTypeDto crewType,
            int quantity,
            int playerGold,
            int shipLevel)
        {
            // Seviye gereksinimi kontrolü
            if (crewType.RequiredLevel > shipLevel)
            {
                return (false, $"Bu crew için gemi seviyesi en az {crewType.RequiredLevel} olmalı. Mevcut seviye: {shipLevel}");
            }

            // Para kontrolü
            var totalCost = crewType.HireCost * quantity;
            if (playerGold < totalCost)
            {
                return (false, $"Yetersiz altın. Gerekli: {totalCost}, Mevcut: {playerGold}");
            }

            // Miktar kontrolü
            if (quantity <= 0 || quantity > 10)
            {
                return (false, "Geçersiz miktar. 1-10 arasında crew işe alabilirsiniz.");
            }

            return (true, string.Empty);
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Crew'ların toplam combat effectiveness'ini hesaplar
        /// </summary>
        public static int CalculateCombatReadiness(Shared.DTOs.CrewDto crewBonuses)
        {
            var score = 0;

            // Temel bonuslar (40 puan)
            score += Math.Min((int)(crewBonuses.TotalAttackPower * 2), 15);
            score += Math.Min((int)(crewBonuses.TotalArmor * 2), 10);
            score += Math.Min((int)(crewBonuses.TotalHitRate), 15);

            // Taktiksel bonuslar (30 puan)
            score += Math.Min((int)(crewBonuses.TotalSpeed), 10);
            score += Math.Min((int)(crewBonuses.TotalManeuverability), 10);
            score += Math.Min((int)(crewBonuses.TotalCriticalHitChance * 2), 10);

            // Crew kalitesi (30 puan)
            score += Math.Min((int)(crewBonuses.AverageTier * 5), 15);
            score += Math.Min((int)(crewBonuses.AverageEfficiency * 15), 15);

            return Math.Min(score, 100);
        }

        /// <summary>
        /// Crew gelişim önerileri oluşturur
        /// </summary>
        public static string[] GenerateCrewRecommendations(
            Dictionary<CrewRole, CrewDto?> currentSlots,
            Dictionary<CrewRole, List<CrewTypeDto>> availableUpgrades)
        {
            var recommendations = new List<string>();

            // Boş slot'ları kontrol et
            var emptyRoles = Enum.GetValues(typeof(CrewRole)).Cast<CrewRole>()
                .Where(role => !currentSlots.ContainsKey(role) || currentSlots[role] == null)
                .ToList();

            if (emptyRoles.Any())
            {
                recommendations.Add($"Boş pozisyonları doldurun: {string.Join(", ", emptyRoles)}");
            }

            // Upgrade fırsatlarını kontrol et
            foreach (var (role, upgrades) in availableUpgrades)
            {
                if (upgrades.Any() && currentSlots.ContainsKey(role) && currentSlots[role] != null)
                {
                    var bestUpgrade = upgrades.OrderByDescending(u => u.Tier).First();
                    recommendations.Add($"{role}: {bestUpgrade.Name} ile upgrade yapın");
                }
            }

            // Genel öneriler
            if (recommendations.Count == 0)
            {
                recommendations.Add("Crew sisteminiz optimize edilmiş görünüyor!");
            }

            return recommendations.ToArray();
        }

        #endregion
    }
} 