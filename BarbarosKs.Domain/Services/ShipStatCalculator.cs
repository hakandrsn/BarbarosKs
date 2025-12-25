using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Domain.Factories;
using BarbarosKs.Shared.Enums;
using System.Linq;

namespace BarbarosKs.Domain.Services
{
    public class ShipStatCalculator
    {
        public ShipStats Calculate(Ship ship)
        {
            var stats = new ShipStats
            {
                AttackPower = ship.AttackPower,
                Speed = ship.Speed,
                Armor = ship.Armor,
                MaxHull = ship.MaxHull,
                MaxVigor = ship.MaxVigor,
                Cooldown = ship.Cooldown,
                Range = ship.Range,
                HitRate = ship.HitRate,
                CriticalHitChance = 0f, // Base crit usually 0 or low
                CriticalHitMultiplier = 1.5f,
                Maneuverability = ship.Maneuverability
            };

            // 1. Ekipman Bonusları
            var equippedItems = ship.Inventory.Where(i => i.IsEquipped).ToList();
            foreach (var invItem in equippedItems)
            {
                var props = ItemFactory.GetEquipmentProperties(invItem.Item);
                if (props != null)
                {
                    stats.AttackPower += props.AttackPowerBonus;
                    stats.Armor += props.ArmorBonus;
                    stats.Speed += props.SpeedBonus;
                    stats.Cooldown *= (1f - (props.ReloadSpeedBonus / 100f)); // % azaltma
                    stats.Maneuverability += props.TurnSpeedBonus;
                }
            }

            // 2. Aktif Gülle Bonusları (Sadece saldırı anında değil, genel statlara etkisi varsa)
            // Genelde gülle 'Hasar' verir, stat değiştirmez ama 'Range' etkileyebilir.
            if (ship.ActiveCannonballCode.HasValue)
            {
                var cannonballItem = ship.Inventory.FirstOrDefault(i => i.ItemCode == ship.ActiveCannonballCode.Value)?.Item;
                if (cannonballItem != null)
                {
                    var cbProps = ItemFactory.GetCannonballProperties(cannonballItem);
                    if (cbProps != null)
                    {
                        // Gülle menzil bonusu verebilir
                        stats.Range += cbProps.RangeBonus;
                        // Gülle isabet oranını değiştirebilir (Accuracy -> HitRate)
                        if (cbProps.Accuracy > 0) stats.HitRate += cbProps.Accuracy;
                        
                        // NOT: Gülle hasarı (BaseDamage) statik bir stat değildir, 
                        // saldırı anında (AttackPower + CannonballDamage) olarak hesaplanır.
                        // Ancak UI'da göstermek istersek buraya 'BonusDamage' alanı açabiliriz.
                    }
                }
            }

            // 3. (İleride) Tayfa Bonusları
            // foreach crew...

            // Validasyon
            if (stats.Cooldown < 0.5f) stats.Cooldown = 0.5f;
            if (stats.Speed < 0) stats.Speed = 0;

            return stats;
        }
    }
}
