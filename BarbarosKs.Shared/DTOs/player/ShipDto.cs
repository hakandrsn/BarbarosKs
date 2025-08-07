// --- Dosya: ShipDtos.cs ---

using System;
using System.Collections.Generic;
using System.Numerics;
using BarbarosKs.Shared.DTOs.stats;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs.player
{
    /// <summary>
    /// Bir geminin, liste görünümlerinde (örn: Gemi Seçim Ekranı) gösterilecek
    /// özet bilgilerini içerir.
    /// </summary>
    public class PlayerShipListDto
    {
        public Guid ShipId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public ShipType ShipType { get; set; }
        public int Level { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Bir geminin tüm detaylarını (istatistikler, envanter, mürettebat vb.) içeren zengin DTO.
    /// Liman veya Hangar gibi detaylı bir görünümde kullanılır.
    /// </summary>
    public class ShipDetailDto // Özet DTO'dan kalıtım alarak kod tekrarını önler
    {
        public Guid ShipId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public int Level { get; set; }
        public int Experience { get; set; }
        public int RequiredExperienceForNextLevel { get; set; }
        public ShipType ShipType { get; set; }

        // Anlık Durum
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }

        // Para
        public int Gold { get; set; }
        public int Silver { get; set; }

        // Temel Savaş Statları (Ekipman ve bonuslar hariç)
        public float AttackPower { get; set; }
        public float Armor { get; set; }
        public float Speed { get; set; }
        public float Maneuverability { get; set; }
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }
    }

    public class EquipmentSlotDto
    {
        public EquipmentSlotType SlotType { get; set; }
        public ItemDto? Item { get; set; }
    }

    public class InventoryItemDto
    {
        public int ItemCode { get; set; }
        public int Quantity { get; set; }
        public ItemDto? Item { get; set; }
    }

    public class ItemDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ItemType Type { get; set; }
        public ItemRarity Rarity { get; set; }
        public int Weight { get; set; }
    }

    public class InventoryDto
    {
        /* ... */
    }

    public class EquipmentDto
    {
        /* ... */
    }
}