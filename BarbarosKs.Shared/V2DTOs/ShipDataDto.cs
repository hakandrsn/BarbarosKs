using System;
using System.Collections.Generic;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Shared.V2Enums
{
    /// <summary>
    /// Unity'nin hem Login sonrası hem de gemi detaylarını görmek için kullandığı ana veri yapısı.
    /// </summary>
    public class ShipDataDto
    {
        // --- KİMLİK ---
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ShipType Type { get; set; }
        public Guid AccountId { get; set; } // Hangi hesaba ait olduğu

        // --- İLERLEME ---
        public int Level { get; set; }
        public long Experience { get; set; }
        public long ExperienceToNextLevel { get; set; }

        // --- DURUM ---
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public int CurrentVigor { get; set; }
        public int MaxVigor { get; set; }
        public bool IsDocked { get; set; }
        public bool IsSinking { get; set; }

        // --- EKONOMİ ---
        public int Gold { get; set; }
        public int Silver { get; set; }

        // --- KONUM ---
        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public float PositionZ { get; set; }
        public float RotationY { get; set; }

        // --- SAVAŞ STATLARI (Genişletilmiş) ---
        public float AttackPower { get; set; }
        public float Speed { get; set; }
        public float Range { get; set; }
        public float Cooldown { get; set; } // ReloadTime yerine Cooldown kullanıyoruz
        public float Armor { get; set; }
        public float Maneuverability { get; set; }

        // --- ŞANS STATLARI ---
        public float HitRate { get; set; }
        public float CriticalHitChance { get; set; }
        public float CriticalHitMultiplier { get; set; }
        public float DodgeChance { get; set; }

        // --- YETENEK & İYİLEŞTİRME ---
        public float SkillPower { get; set; }
        public float SkillCooldownReduction { get; set; }
        public float HealingPower { get; set; }
        public float HealingHitRate { get; set; }
        public float HealingCriticalChance { get; set; }
        public float HealingCriticalMultiplier { get; set; }
        public float HealingRange { get; set; }

        // --- TİCARET & KEŞİF ---
        public int TradeCapacity { get; set; }
        public float ExplorationRange { get; set; }

        // --- AKTİF SEÇİMLER ---
        public int? ActiveCannonballItemId { get; set; }

        // --- İÇERİK ---
        public List<InventoryDto> Inventory { get; set; } = new List<InventoryDto>();
        public List<CrewSlotDto> CrewSlots { get; set; } = new List<CrewSlotDto>();
    }
}