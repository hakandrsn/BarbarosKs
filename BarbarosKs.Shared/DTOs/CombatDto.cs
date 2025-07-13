using System;
using System.Collections.Generic;
using System.Numerics;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Combat result DTO for MMO combat system
    /// GameServer CombatManager ile Unity Client arasında combat events için
    /// </summary>
    public class CombatResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public DamageCalculation? DamageResult { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        // Combat context
        public Guid AttackerId { get; set; }
        public Guid TargetId { get; set; }
        public string AttackType { get; set; } = string.Empty;

        public static CombatResult Success(DamageCalculation? damage = null) => 
            new CombatResult() { IsSuccess = true, Message = "Success", DamageResult = damage };

        public static CombatResult Failed(string message) => 
            new CombatResult() { IsSuccess = false, Message = message };
    }

    /// <summary>
    /// Damage calculation details DTO
    /// </summary>
    public class DamageCalculation
    {
        public float BaseDamage { get; set; }
        public float FinalDamage { get; set; }
        public bool IsCritical { get; set; }
        public bool IsHit { get; set; }
        public float HitChance { get; set; }
        public float ArmorReduction { get; set; }
        public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
        
        // Bonus details
        public float CrewBonus { get; set; }
        public float EquipmentBonus { get; set; }
        public float CannonballBonus { get; set; }
    }

    /// <summary>
    /// Damage event DTO for combat tracking
    /// </summary>
    public class DamageEvent
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public float Damage { get; set; }
        public bool IsCritical { get; set; }
        public string DamageType { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        // Additional context
        public Vector3? Position { get; set; }
        public int CannonballTypeUsed { get; set; }
    }

    /// <summary>
    /// Combat event DTO for broadcasting
    /// </summary>
    public class CombatEvent
    {
        public string EventType { get; set; } = string.Empty;
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public float Damage { get; set; }
        public bool IsCritical { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        // Event specific data
        public Dictionary<string, object> EventData { get; set; } = new Dictionary<string, object>();
    }

    /// <summary>
    /// Validation result DTO
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime ValidatedAt { get; set; } = DateTime.UtcNow;

        public static ValidationResult Valid() => new ValidationResult() { IsValid = true };
        public static ValidationResult Invalid(string reason) => new ValidationResult() { IsValid = false, Reason = reason };
    }

    /// <summary>
    /// Combat state DTO for ongoing combats
    /// </summary>
    public class CombatState
    {
        public Guid CombatId { get; set; }
        public Guid[] Participants { get; set; } = Array.Empty<Guid>();
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool IsActive { get; set; }
        public string CombatType { get; set; } = "PrimaryAttack"; // PrimaryAttack, AOE, Special
        
        // Combat statistics
        public int TotalDamageDealt { get; set; }
        public int TotalHits { get; set; }
        public int TotalMisses { get; set; }
        public int CriticalHits { get; set; }
    }

    /// <summary>
    /// Combat request DTO for client-server communication
    /// </summary>
    public class CombatRequestDto
    {
        public Guid AttackerId { get; set; }
        public Guid TargetId { get; set; }
        public string AttackType { get; set; } = "PRIMARY";
        public Vector3? TargetPosition { get; set; }
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
        public DateTime RequestTime { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Combat statistics DTO for performance monitoring
    /// </summary>
    public class CombatStatistics
    {
        public int TotalCombats { get; set; }
        public int ActiveCombats { get; set; }
        public float AverageCombatDuration { get; set; }
        public float AverageDamagePerAttack { get; set; }
        public float CriticalHitRate { get; set; }
        public float HitRate { get; set; }
        public DateTime StatisticsTime { get; set; } = DateTime.UtcNow;
        
        // Performance metrics
        public int CombatsPerSecond { get; set; }
        public float AverageCalculationTime { get; set; }
    }

} 