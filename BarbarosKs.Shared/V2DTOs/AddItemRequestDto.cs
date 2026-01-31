using System;
using System.ComponentModel.DataAnnotations;

namespace BarbarosKs.Shared.V2DTOs
{
    public class AddItemToShipRequestDto
    {
        [Required]
        public Guid ShipId { get; set; }

        [Required]
        public int ItemCode { get; set; } // Örn: 120001 (Taş Güllesi)

        [Required]
        [Range(1, 10000)]
        public int Quantity { get; set; } // Örn: 50 adet
    }
}