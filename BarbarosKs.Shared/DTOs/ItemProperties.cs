using System;

using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    public abstract class ItemPropertiesBase
    {
        // Ortak özellikler buraya
    }

    public class CannonballProperties : ItemPropertiesBase
    {
        public int BaseDamage { get; set; }
        public int RangeBonus { get; set; }
        public int Speed { get; set; }
        public float Accuracy { get; set; }
        public float CriticalChance { get; set; }
        
        public string ImpactEffect { get; set; } = string.Empty;
        public string TrailEffect { get; set; } = string.Empty;
        
        // Özel Efektler (Nullable)
        public int? PoisonDamage { get; set; }
        public float? PoisonDuration { get; set; }
        public int? FireDamage { get; set; }
        public float? FireDuration { get; set; }
        public int? SlowEffect { get; set; }
        public float? SlowDuration { get; set; }
        public int? ArmorPiercing { get; set; }
        public int? StructureDamage { get; set; } // Gemiye ekstra hasar
        public int? CrewDamage { get; set; } // Tayfaya hasar
    }

    public class EquipmentProperties : ItemPropertiesBase
    {
        public float AttackPowerBonus { get; set; }
        public float ArmorBonus { get; set; }
        public float SpeedBonus { get; set; }
        public float ReloadSpeedBonus { get; set; }
        public float TurnSpeedBonus { get; set; }
    }

    public class ConsumableProperties : ItemPropertiesBase
    {
        public int HealAmount { get; set; }
        public int RepairAmount { get; set; }
        public string BuffName { get; set; } = string.Empty;
        public float BuffDuration { get; set; }
        public float BuffValue { get; set; }
    }
}
