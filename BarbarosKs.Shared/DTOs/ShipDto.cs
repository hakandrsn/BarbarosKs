using System;
using System.Collections.Generic;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Shared.DTOs
{
    // --- CREATE & LIST DTOs ---

    public class CreateShipRequestDto
    {
        public string ShipName { get; set; } = string.Empty;
        public ShipType ShipType { get; set; }
    }

    public class PlayerShipListDto
    {
        public Guid ShipId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public ShipType ShipType { get; set; }
        public int Level { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public bool IsActive { get; set; }
    }

    // --- GAMEPLAY DATA DTOs ---

    /// <summary>
    /// Oyuncu oyuna girerken (Login/Spawn) gönderilen tam paket.
    /// Client bu veriyi alıp RAM'e (Session) yazar.
    /// </summary>
    public class ShipData
    {
        public Guid ShipId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public ShipType ShipType { get; set; }
        public int Level { get; set; }
        public long Experience { get; set; }
        public DateTime LastActivity { get; set; }
        public bool IsDocked { get; set; }
        public bool IsSinking { get; set; }
        
        // Transform
        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public float PositionZ { get; set; }
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }

        // Resources
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }
        public int Gold { get; set; }
        public int Silver { get; set; }

        // Combat
        public int? ActiveCannonballCode { get; set; }
        
        // Lists
        public ICollection<InventoryDto> Cannonballs { get; set; } = new List<InventoryDto>();
        public List<int> ActiveCrewCodes { get; set; } = new List<int>(); // Client'ın hesaplama yapması için gerekli crew listesi
    }

    /// <summary>
    /// Redis veya Anlık Sunucu Durumu için hafif DTO
    /// </summary>
    public class ShipCombatStateDto
    {
        public Guid ShipId { get; set; }
        public Guid PlayerId { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public bool IsInCombat { get; set; }
        public DateTime LastActivity { get; set; }

        public void ApplyDamage(int damage)
        {
            CurrentHull = Math.Max(0, CurrentHull - damage);
        }
    }
}