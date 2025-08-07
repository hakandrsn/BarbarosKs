using System;
using System.Numerics;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipData
    {
        public Guid ShipId { get; set; }
        public Guid PlayerId { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }
        public int Level { get; set; }
        public int Experience { get; set; }
        public int Gold { get; set; }
        public int Silver { get; set; }
        public ShipType ShipType { get; set; }
        public bool IsInCombat { get; set; }
        public bool IsDocked { get; set; }
        public bool IsSinking { get; set; }
        public DateTime LastActivity { get; set; }

        public void TakeDamage(int damage)
        {
            CurrentHull = Math.Max(0, CurrentHull - damage);
            if (CurrentHull <= 0) IsSinking = true;
        }
    }
}