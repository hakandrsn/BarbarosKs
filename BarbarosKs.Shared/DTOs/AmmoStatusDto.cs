using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Real-time ammo status DTO - GameServer AmmoManager ile Unity Client sync
    /// </summary>
    public class AmmoStatus
    {
        public Guid ShipId { get; set; } = Guid.Empty;
        public int CurrentAmmo { get; set; } = 0;
        public int TotalAmmo { get; set; } = 0;
        public int MaxCapacity { get; set; } = 100;
        public int SelectedCannonballType { get; set; } = 0;
        public Dictionary<int, int> CannonballTypes { get; set; } = new Dictionary<int, int>();
        public bool IsReloading { get; set; } = false;
        public double ReloadTimeRemaining { get; set; } = 0;
        public float AmmoPercentage { get; set; } = 0;

        // Real-time tracking
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
        public DateTime LastFired { get; set; }
        public DateTime ReloadStartTime { get; set; }
    }

    /// <summary>
    /// Ammo consumption result DTO
    /// </summary>
    public class AmmoConsumeData
    {
        public int CannonballTypeUsed { get; set; }
        public int RemainingAmmo { get; set; }
        public int TotalAmmo { get; set; }
        public CannonballBonusesDto CannonballBonuses { get; set; } = new CannonballBonusesDto();
        public double ReloadTimeSeconds { get; set; }
        public DateTime ConsumedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Ammo check result DTO
    /// </summary>
    public class AmmoCheckResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public AmmoConsumeData? ConsumeData { get; set; }
        public DateTime CheckTime { get; set; } = DateTime.UtcNow;

        public static AmmoCheckResult Success(AmmoConsumeData data) => 
            new AmmoCheckResult() { IsSuccess = true, ConsumeData = data, Message = "Success" };

        public static AmmoCheckResult Failed(string message) => 
            new AmmoCheckResult() { IsSuccess = false, Message = message };
    }

    /// <summary>
    /// Cannonball bonuses DTO for combat calculations
    /// </summary>
    public class CannonballBonusesDto
    {
        public float DamageBonus { get; set; }
        public float RangeBonus { get; set; }
        public float AccuracyBonus { get; set; }
        public float CriticalChanceBonus { get; set; }
        public float SpeedMultiplier { get; set; } = 1f;
        public string SpecialEffects { get; set; } = string.Empty;
        
        public CannonballBonusesDto()
        {
            // Initialize all to 0 except SpeedMultiplier
            SpeedMultiplier = 1f;
        }
    }

    /// <summary>
    /// Ammo request DTO for client-server communication
    /// </summary>
    public class AmmoRequestDto
    {
        public Guid ShipId { get; set; }
        public string RequestType { get; set; } = string.Empty; // "STATUS", "RELOAD", "CHANGE_TYPE"
        public int? NewCannonballType { get; set; }
        public DateTime RequestTime { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Ammo statistics for performance monitoring
    /// </summary>
    public class AmmoStatistics
    {
        public int TotalTrackedShips { get; set; }
        public int TotalAmmo { get; set; }
        public float AverageAmmoPerShip { get; set; }
        public int ShipsCurrentlyReloading { get; set; }
        public double ReloadTimeSeconds { get; set; }
        public int AmmoPerAttack { get; set; }
        public DateTime StatisticsTime { get; set; } = DateTime.UtcNow;
    }
} 