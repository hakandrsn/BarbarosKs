// BarbarosKs.Shared/DTOs/AttackRequestDto.cs

using System;

namespace BarbarosKs.Shared.DTOs
{
    public class AttackRequestDto
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
    }
}