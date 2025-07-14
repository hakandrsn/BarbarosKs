// --- Dosya: ShipDtos.cs ---

using System;
using System.Collections.Generic;
using System.Numerics;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Bir geminin, liste görünümlerinde (örn: Gemi Seçim Ekranı) gösterilecek
    /// özet bilgilerini içerir.
    /// </summary>
    public class ShipSummaryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ShipType Type { get; set; }
        public int Level { get; set; }
        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Bir geminin tüm detaylarını (istatistikler, envanter, mürettebat vb.) içeren zengin DTO.
    /// Liman veya Hangar gibi detaylı bir görünümde kullanılır.
    /// </summary>
    public class ShipDetailDto : ShipSummaryDto // Özet DTO'dan kalıtım alarak kod tekrarını önler
    {
        // Position
        public float PositionX { get; set; }
        public float PositionY { get; set; }

        public float PositionZ { get; set; }

        // Rotation
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }

        // Temel statlar
        public int CurrentVigor { get; set; } // Yetenek Enerjisi (Mana)
        public int MaxVigor { get; set; } // Yetenek Enerjisi (Mana)

        // --- SAVAŞ STATLARı ---
        public float AttackPower { get; set; } // Normal saldırı gücü
        public float AttackRate { get; set; }
        public float Range { get; set; }
        public float Armor { get; set; } // Zırh (gelen hasarı azaltma oranı %)
        public float Speed { get; set; } // Hız
        public float Maneuverability { get; set; } // Manevra Kabiliyeti
        public float CannonPower { get; set; } // Normal top gücü (çarpan)
        public float HitRate { get; set; } // Normal top isabet oranı (%)
        public float CriticalHitChance { get; set; } // Normal top kritik vuruş şansı (%)
        public float CriticalHitDamage { get; set; } // Normal top kritik vuruş hasarı (çarpan)
        public float SkillPower { get; set; } // Yetenek gücü (çarpan)
        public float SkillCooldownReduction { get; set; } // Yetenek bekleme süresi azaltma (%)
        public float DodgeChance { get; set; } // Kaçınma şansı (%)

        // --- ŞİFA TOPU STATLARı ---
        public float HealingPower { get; set; } // Şifa gücü (temel şifa miktarı)
        public float HealingCannonPower { get; set; } // Şifa topu gücü (çarpan)
        public float HealingHitRate { get; set; } // Şifa topu isabet oranı (%)
        public float HealingCriticalChance { get; set; } // Şifa topu kritik şansı (%)
        public float HealingCriticalMultiplier { get; set; } // Şifa topu kritik çarpanı
        public float HealingRange { get; set; } // Şifa topu menzili

        // --- TİCARET VE KEŞİF STATLARı ---
        public int TradeCapacity { get; set; } // Ticaret Kapasitesi
        public float ExplorationRange { get; set; } // Keşif Menzili

        // --- İLERLEME (PROGRESSION) ---
        public int Experience { get; set; } = 0;

        public int RequiredExperienceForNextLevel { get; set; }

        // --- GEMİYE ÖZEL PARA BİRİMİ ---
        public int Gold { get; set; }
        public int Silver { get; set; }

        // --- DURUM ---
        public bool IsInCombat { get; set; } = false;
        public bool IsDocked { get; set; } = true; // Limanda mı?

        // --- AMBAR (HOLD) SİSTEMİ ---
        public int MaxHoldWeight { get; set; } = 100; // Kg
        public List<InventoryItemDto> Hold { get; set; } = new List<InventoryItemDto>();
        public List<ShipCannonballInventoryDto> CannonballInventory { get; set; } = new List<ShipCannonballInventoryDto>();
        public Guid PlayerId { get; private set; }

        // --- GÜLLE SİSTEMİ ---
        public int? ActiveCannonballCode { get; set; }
        public DateTime CreatedAt { get; set; }

        // Savaş İstatistikleri
        public int Victories { get; set; }

        public int Defeats { get; set; }

        // --- TAYFA İLİŞKİSİ ---
        public List<ShipCrewDto> Crew { get; set; } = new List<ShipCrewDto>();
        public List<EquipmentSlotDto> Equipment { get; set; } = new List<EquipmentSlotDto>();
    }

    /// <summary>
    /// Gerçek zamanlı oyun sunucusunda, bir geminin diğer oyuncular tarafından
    /// görülmesi için gereken minimum veriyi içerir.
    /// </summary>
    public class InGameShipDto
    {
        public Guid Id { get; set; }
        public Guid PlayerId { get; set; }
        public string ShipName { get; set; } = string.Empty;
        public string PlayerUsername { get; set; } = string.Empty;

        public int CurrentHull { get; set; }
        public int MaxHull { get; set; }

        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }

        public bool IsInCombat { get; set; }
        // ... bayrak, renk gibi görsel veriler ...
    }
}