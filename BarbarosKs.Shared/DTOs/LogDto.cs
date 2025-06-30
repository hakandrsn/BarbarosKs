using System;

namespace BarbarosKs.Shared.DTOs
{
    public class ShipLogDto
    {
        public Guid Id { get; set; }
        public string Message { get; set; }
        public DateTime Timestamp { get; set; }
    }
}