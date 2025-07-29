using System;

namespace BarbarosKs.Shared.DTOs.player
{
    public class DisconnectProcess
    {
        public Guid ShipId { get; set; }
        public string? Reason { get; set; }
    }

    public class SetLocationAndRotation
    {
        // Location
        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public float PositionZ { get; set; }
        // Rotation
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
    }
}