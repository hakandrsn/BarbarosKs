namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Crew işe alma isteği için DTO
    /// </summary>
    public class HireCrewRequestDto
    {
        /// <summary>
        /// İşe alınacak crew tipinin ID'si
        /// </summary>
        public int CrewTypeId { get; set; }

        /// <summary>
        /// Kaç tane crew işe alınacak
        /// </summary>
        public int Quantity { get; set; } = 1;

        /// <summary>
        /// Toplam maliyet (client tarafından hesaplanabilir, doğrulama için)
        /// </summary>
        public int? ExpectedCost { get; set; }

        /// <summary>
        /// Özel notlar (opsiyonel)
        /// </summary>
        public string? Notes { get; set; }
    }
} 