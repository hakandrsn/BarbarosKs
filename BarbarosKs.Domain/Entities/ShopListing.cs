using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Domain.Entities
{
    public class ShopListing
    {
        [Key] public Guid Id { get; set; } = Guid.NewGuid();

        [Required] public string PortId { get; set; } = string.Empty; // Hangi limanda
        
        [Required] public int ItemCode { get; set; }
        // [ForeignKey("ItemCode")] public Item Item { get; set; } // İlişki opsiyonel, kod üzerinden gidilebilir

        public int Price { get; set; }
        public int CurrencyType { get; set; } = 0; // 0: Gold, 1: Silver, 2: Pearls
        public int Stock { get; set; } = -1; // -1: Sınırsız

        public bool IsActive { get; set; } = true;
    }
}
