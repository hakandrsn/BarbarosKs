using System;

namespace BarbarosKs.Shared.DTOs.player
{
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
}