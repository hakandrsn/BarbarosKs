using System;
using System.Collections.Generic;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2DTOs;

namespace BarbarosKs.Shared.DTOs
{
    public class InventoryDto
    {
        public int ItemCode { get; set; }
        public int Quantity { get; set; }
        public ItemDto? Item { get; set; }
    }

    public class InventoryProcess
    {
        public Guid ShipId { get; set; }
        public int ItemCode { get; set; }
        public int InventorySlotId { get; set; }
    }

    public class AddItemProcess
    {
        public Guid ShipId { get; set; }
        public int ItemCode { get; set; }
        public int Quantity { get; set; }
        public string Source { get; set; } = string.Empty;
        public string? Reason { get; set; }
    }

    public class MoveItemProcess
    {
        public Guid ShipId { get; set; }
        public int ItemCode { get; set; }
        public int FromSlot { get; set; }
        public int ToSlot { get; set; }
    }

    public class EquipItemProcess
    {
        public Guid ShipId { get; set; }
        public int ItemCode { get; set; }
        public int InventorySlot { get; set; }
        public int EquipmentSlotType { get; set; }
    }

    public class UnequipItemProcess
    {
        public Guid ShipId { get; set; }
        public int EquipmentSlotType { get; set; }
    }
    
    public class AddItemResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public InventoryDto? Item { get; set; }
        public int NewQuantity { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int TotalRequested { get; set; }
        public int TotalAdded { get; set; }
        public int AddedToStack { get; set; }
        public int CreatedNewStack { get; set; }
        public List<InventoryDto> CreatedStacks { get; set; } = new List<InventoryDto>();
        public List<InventoryDto> UpdatedStacks { get; set; } = new List<InventoryDto>();
    }
}