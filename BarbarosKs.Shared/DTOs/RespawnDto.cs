using System;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipRespawnResultDto
    {
        public Guid ShipId { get; set; }
        public Guid PlayerId { get; set; }

        // Position & Rotation (primitive)
        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public float PositionZ { get; set; }
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }

        // Health & Vigor
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }

        public DateTime RespawnedAt { get; set; }
    }
}


