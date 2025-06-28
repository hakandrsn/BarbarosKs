using System;
using System.Collections.Generic;

namespace BarbarosKs.core.DTOs
{
    public class ShipDetailDto : ShipSummaryDto
    {
        public int CurrentHullDurability { get; set; }
        public int BaseHullDurability { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public int Speed { get; set; }
        public int Capacity { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastBattleAt { get; set; }
        public Guid PlayerId { get; set; }
        public List<ItemDto> Items { get; set; } = new List<ItemDto>();
        public List<CrewMemberDto> Crew { get; set; } = new List<CrewMemberDto>();
    }


    public class ShipDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }

        // Seviye bilgileri
        public int Level { get; set; }
        public int Experience { get; set; }
        public int RequiredExperienceForNextLevel { get; set; }
        public int ExperiencePercentage { get; set; }

        // Durum bilgileri
        public string CurrentPosition { get; set; }
        public string? Destination { get; set; }
        public DateTime? EstimatedArrival { get; set; }
        public bool IsInCombat { get; set; }
        public bool IsDocked { get; set; }
        public bool IsSinking { get; set; }
        public bool IsRepairing { get; set; }
        public float RepairProgress { get; set; }

        // Para ve kaynaklar
        public int Gold { get; set; }
        public int CurrentSupplies { get; set; }
        public int MaxSupplies { get; set; }
        public int SuppliesPercentage { get; set; }

        // Mürettebat
        public int CurrentCrewCount { get; set; }
        public int CrewCapacity { get; set; }
        public int CrewMorale { get; set; }

        // Kargo
        public int CurrentCargoLoad { get; set; }
        public int MaxCargoCapacity { get; set; }
        public int CargoPercentage { get; set; }

        // İstatistikler
        public Dictionary<string, float> BaseStats { get; set; } = new Dictionary<string, float>();
        public Dictionary<string, float> CurrentStats { get; set; } = new Dictionary<string, float>();
        public int HullPercentage { get; set; }

        // Savaş istatistikleri
        public int TotalVictories { get; set; }
        public int TotalDefeats { get; set; }
        public int ShipsDestroyed { get; set; }

        // Özelleştirme
        public string? FlagImageUrl { get; set; }
        public string? HullPaintColor { get; set; }

        // Ekipman özetleri
        public Dictionary<string, EquipmentSummaryDto> Equipment { get; set; } =
            new Dictionary<string, EquipmentSummaryDto>();

        // Envanter özeti
        public int TotalInventoryItems { get; set; }
        public List<InventorySummaryDto> ValuableInventoryItems { get; set; } = new List<InventorySummaryDto>();

        // Günlük
        public List<ShipLogDto> RecentLogs { get; set; } = new List<ShipLogDto>();
    }

    public class ShipSummaryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public bool IsActive { get; set; }
        public string CurrentPosition { get; set; }
        public bool IsInCombat { get; set; }
        public int HullPercentage { get; set; }
        public float CurrentFirepower { get; set; }
        public int Gold { get; set; }
    }
}