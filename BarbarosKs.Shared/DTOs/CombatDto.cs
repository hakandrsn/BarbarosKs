using System;

namespace BarbarosKs.Shared.DTOs
{
    public class CombatResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public DamageCalculation? DamageResult { get; set; }

        public static CombatResult Success(DamageCalculation? damage = null)
        {
            return new CombatResult { IsSuccess = true, Message = "Success", DamageResult = damage };
        }

        public static CombatResult Failed(string message)
        {
            return new CombatResult { IsSuccess = false, Message = message };
        }
    }

    public class DamageCalculation
    {
        public float BaseDamage { get; set; }
        public float FinalDamage { get; set; }
        public bool IsCritical { get; set; }
        public bool IsHit { get; set; }
        public float HitChance { get; set; }
        public float ArmorReduction { get; set; }
    }

    public class DamageEvent
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public float Damage { get; set; }
        public bool IsCritical { get; set; }
        public string DamageType { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class CombatEvent
    {
        public string EventType { get; set; } = string.Empty;
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public float Damage { get; set; }
        public bool IsCritical { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class CombatState
    {
        public Guid CombatId { get; set; }
        public Guid[] Participants { get; set; } = Array.Empty<Guid>();
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool IsActive { get; set; }
    }
}