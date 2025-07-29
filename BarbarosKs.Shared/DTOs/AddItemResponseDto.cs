using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Item ekleme işlemi sonucu için detaylı response
    /// </summary>
    public class AddItemResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int TotalRequested { get; set; }
        public int TotalAdded { get; set; }
        public int RemainingNotAdded { get; set; }
        public int StacksCreated { get; set; }
        public int StacksUpdated { get; set; }
        public List<InventoryItemDto> CreatedStacks { get; set; } = new List<InventoryItemDto>();
        public List<InventoryItemDto> UpdatedStacks { get; set; } = new List<InventoryItemDto>();
        public string Reason { get; set; } = string.Empty; // Neden eklenemedi (envanter dolu, item bulunamadı vb.)
    }
} 