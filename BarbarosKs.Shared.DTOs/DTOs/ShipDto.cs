// --- Dosya: ShipDtos.cs ---

using System;
using System.Collections.Generic;
using System.Numerics;

namespace BarbarosKs.Shared.DTOs.DTOs
{
    /// <summary>
    /// Bir geminin, liste görünümlerinde (örn: Gemi Seçim Ekranı) gösterilecek
    /// özet bilgilerini içerir.
    /// </summary>
    public class ShipSummaryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "Sloop", "Galleon" gibi
        public int Level { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Bir geminin tüm detaylarını (istatistikler, envanter, mürettebat vb.) içeren zengin DTO.
    /// Liman veya Hangar gibi detaylı bir görünümde kullanılır.
    /// </summary>
    public class ShipDetailDto : ShipSummaryDto // Özet DTO'dan kalıtım alarak kod tekrarını önler
    {
        // İlerleme
        public int Experience { get; set; }
        public int RequiredExperienceForNextLevel { get; set; }

        // Kaynaklar
        public int Gold { get; set; }
        public int CurrentCrewCount { get; set; }
        public int CrewCapacity { get; set; }
        public int CurrentHoldWeight { get; set; }
        public int MaxHoldWeight { get; set; }
        
        // Savaş İstatistikleri
        public int Victories { get; set; }
        public int Defeats { get; set; }

        // İlişkili Veriler
        public List<InventoryItemDto> Hold { get; set; } = new List<InventoryItemDto>();
        public List<EquipmentSlotDto> Equipment { get; set; } = new List<EquipmentSlotDto>();
    }
    
    /// <summary>
    /// Gerçek zamanlı oyun sunucusunda, bir geminin diğer oyuncular tarafından
    /// görülmesi için gereken minimum veriyi içerir.
    /// </summary>
    public class InGameShipDto
    {
        public Guid Id { get; set; }
        public Guid PlayerId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public string PlayerUsername { get; set; } = string.Empty;
        
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }

        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        
        public bool IsInCombat { get; set; }
        // ... bayrak, renk gibi görsel veriler ...
    }
}