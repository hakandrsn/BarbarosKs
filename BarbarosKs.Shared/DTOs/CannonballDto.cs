using System;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Güllelerin temel tanım verisi (GameDataService ve API için)
    /// </summary>
    public class CannonballDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IconName { get; set; } = string.Empty;
        
        // --- Combat Stats (CSV ile uyumlu) ---
        public int BaseDamage { get; set; }
        public float Speed { get; set; }        // Mermi hızı
        public float Range { get; set; }        // Menzil
        public float Cooldown { get; set; }     // Atış sıklığı
        public int MaxStackSize { get; set; }
        
        // --- Economics ---
        public int PurchasePrice { get; set; }
        public int SellPrice { get; set; }
        public int RequiredLevel { get; set; }
        public ItemRarity Rarity { get; set; }
        
        // --- Abilities ---
        public CannonballAbilityParams AbilityParams { get; set; }
    }

    /// <summary>
    /// CSV'deki JSON params alanını karşılar.
    /// </summary>
    public class CannonballAbilityParams
    {
        public string impactEffect { get; set; }
        public string trailEffect { get; set; }
        
        // Özel Efekt Değişkenleri (Nullable çünkü her gülle hepsine sahip değil)
        public int? armorPiercing { get; set; }    // Zırh Delici
        public int? sailDamage { get; set; }       // Zincir
        public int? crewDamage { get; set; }       // Zincir
        public int? poisonDamage { get; set; }     // Zehir
        public float? poisonDuration { get; set; }
        public int? burnDamage { get; set; }       // Alev
        public float? burnDuration { get; set; }
        public int? slowEffect { get; set; }       // Buz
        public float? slowDuration { get; set; }
        public int? chainTargets { get; set; }     // Şok (Sektirme)
        public int? chainDamage { get; set; }
        public int? manaDrain { get; set; }        // Mistik
        public int? magicDamage { get; set; }
        public int? holyDamage { get; set; }       // Işık
        public int? blindEffect { get; set; }
        public int? lifeDrain { get; set; }        // Karanlık
        public int? curseEffect { get; set; }
        public int? bleedDamage { get; set; }      // Çivili
        public float? bleedDuration { get; set; }
        public int? areaDamage { get; set; }       // Mahvedici
        public float? areaRadius { get; set; }
        public int? fragments { get; set; }        // Şarapnel
        public float? spreadRadius { get; set; }
    }

    /// <summary>
    /// Gemi üzerindeki mermi envanteri
    /// </summary>
    public class ShipCannonballInventoryDto
    {
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
    }

    // --- REQUEST DTOs ---

    public class PurchaseCannonballRequestDto
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
    }

    public class SetActiveCannonballRequestDto
    {
        public Guid ShipId { get; set; }
        public int CannonballCode { get; set; }
    }

    public class CreateCannonballTypeRequestDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int BaseDamage { get; set; }
        public float RangeBonus { get; set; }
        public int PurchasePrice { get; set; }
        public int SellPrice { get; set; }
        public int RequiredLevel { get; set; }
        public ItemRarity Rarity { get; set; }
        public int MaxStackSize { get; set; }
        public int Weight { get; set; }
        public string SpecialEffectsJson { get; set; } = string.Empty;
        public float CriticalChanceBonus { get; set; }
    }



    public class ChangeCannonballRequestDto
    {
        public Guid ShipId { get; set; }
        public int NewCannonballCode { get; set; }
    }
}
