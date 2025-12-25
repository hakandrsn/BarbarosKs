using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities
{
    public class ShipSkin
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();

        [Required] public Guid PlayerId { get; set; }
        // public Player Player { get; set; } // Navigation property if needed

        [Required] public int SkinItemCode { get; set; } // ItemCode from Items table (Type=Cosmetic)

        public bool IsUnlocked { get; set; } = true;
        public DateTime UnlockedAt { get; set; } = DateTime.UtcNow;
    }
}
