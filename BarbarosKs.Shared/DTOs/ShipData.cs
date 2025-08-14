using System;
using System.Collections.Generic;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipData
    {
        public string ShipName { get; set; } = string.Empty;
        public int? ActiveCannonballCode { get; set; }

        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public float PositionZ { get; set; }
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
        public int Level { get; set; }
        public int Experience { get; set; }
        public int Gold { get; set; }
        public int Silver { get; set; }
        public ShipType ShipType { get; set; }
        public bool IsDocked { get; set; }
        public bool IsSinking { get; set; }
        public DateTime LastActivity { get; set; }

        public List<ShipCannonballInventoryDto> Cannonballs { get; set; } = new List<ShipCannonballInventoryDto>();
    }

    /// <summary>
    /// Combat state DTO - canlı HP/Vigor ve temel kimlik bilgileri
    /// ship:combat-state:{shipId} anahtarında saklanır
    /// </summary>
    public class ShipCombatStateDto
    {
        public Guid ShipId { get; set; }
        public Guid PlayerId { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }
        public bool IsInCombat { get; set; }
        public DateTime LastActivity { get; set; }

        public void TakeDamage(int damage)
        {
            if (damage <= 0) return;
            CurrentHull = Math.Max(0, CurrentHull - damage);
        }
    }
}