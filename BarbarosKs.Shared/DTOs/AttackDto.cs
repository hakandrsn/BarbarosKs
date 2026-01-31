using System;

namespace BarbarosKs.Shared.DTOs
{
    public class AttackRequestDto
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
    }
    
    public class AttackResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int Damage { get; set; }
        public bool IsCritical { get; set; }
        public bool IsHit { get; set; }
    }
}