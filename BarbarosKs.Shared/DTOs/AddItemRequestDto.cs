using System;
using System.ComponentModel.DataAnnotations;

namespace BarbarosKs.Shared.DTOs
{
    public class AddItemRequestDto
    {
        [Required]
        public Guid ShipId { get; set; }

        [Required]
        public int ItemCode { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
        public int Quantity { get; set; }

        [Required]
        [MaxLength(100)]
        public string Source { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Reason { get; set; }
    }
}
