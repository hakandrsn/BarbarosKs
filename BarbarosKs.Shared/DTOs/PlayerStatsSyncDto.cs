using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs
{
    public class PlayerStatsSyncDto
    {
        public Guid PlayerId { get; set; }
        public Guid ShipId { get; set; }
        
        // Stats to sync
        public int CurrentHull { get; set; }
        public int CurrentVigor { get; set; }
        public int CurrentExp { get; set; }
        public int CurrentLevel { get; set; }
        
        // Ammo usage (Dictionary<CannonballCode, Quantity>)
        public Dictionary<int, int> AmmoUsage { get; set; } = new Dictionary<int, int>();
        
        // Fuel/Resources usage can be added here
    }

    public class BatchSyncRequestDto
    {
        public List<PlayerStatsSyncDto> Updates { get; set; } = new List<PlayerStatsSyncDto>();
    }
}
