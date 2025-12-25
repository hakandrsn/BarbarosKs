using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.V2Enums;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Factories
{
    public class ShipFactory(GameDbContext context)
    {
        public async Task<Ship> CreateShipAsync(ShipType type, string name, Guid playerId, Guid accountId)
        {
            // 1. Geminin temel statlarını belirle
            var stats = GetStatsByType(type);

            // 2. Entity'i oluştur (Artık statları constructor'a veriyoruz)
            var ship = new Ship(name, type, playerId, accountId, stats);

            // 3. Başlangıç Eşyalarını Ekle
            await AddStarterItemsAsync(ship, type);

            return ship;
        }

        private ShipBaseStats GetStatsByType(ShipType type)
        {
            // Varsayılan (Default) değerler üzerinden farkları ayarlıyoruz
            var baseStats = new ShipBaseStats
            {
                MaxHull = 300, MaxVigor = 100, Speed = 14f, AttackPower = 20f, Armor = 10f,
                Maneuverability = 100f, Cooldown = 3.0f, Range = 150f, TradeCapacity = 200,

                // Yeni Eklenenler (Default)
                HitRate = 85f, CriticalHitChance = 5f, CriticalHitMultiplier = 150f, DodgeChance = 5f,
                SkillPower = 0f, SkillCooldownReduction = 0f,
                HealingPower = 0f, HealingHitRate = 100f, HealingCriticalChance = 0f, HealingCriticalMultiplier = 100f,
                HealingRange = 0f,
                ExplorationRange = 100f
            };

            switch (type)
            {
                case ShipType.Gonzales: // Hızlı
                    baseStats.MaxHull = 250;
                    baseStats.Speed = 18f;
                    baseStats.AttackPower = 15f;
                    baseStats.Cooldown = 2.0f;
                    baseStats.Maneuverability = 120f;
                    baseStats.DodgeChance = 15f; // Gonzales kaçabilir
                    break;

                case ShipType.Zoro: // Savaşçı
                    baseStats.MaxHull = 400;
                    baseStats.MaxVigor = 120;
                    baseStats.Speed = 10f;
                    baseStats.AttackPower = 25f;
                    baseStats.Armor = 15f;
                    baseStats.CriticalHitChance = 10f; // Zoro kritik vurur
                    break;

                case ShipType.Aziz: // Support
                    baseStats.MaxHull = 350;
                    baseStats.AttackPower = 10f;
                    baseStats.TradeCapacity = 500;
                    baseStats.HealingPower = 30f; // Aziz iyileştirir
                    baseStats.HealingRange = 120f;
                    break;
                case ShipType.Bazengineer:
                    baseStats.MaxHull = 350;
                    baseStats.AttackPower = 10f;
                    baseStats.TradeCapacity = 500;
                    baseStats.HealingPower = 20f; 
                    baseStats.HealingRange = 120f;
                    break;
                case ShipType.Marta:
                    baseStats.MaxHull = 350;
                    baseStats.AttackPower = 10f;
                    baseStats.TradeCapacity = 500;
                    baseStats.HealingPower = 20f;
                    baseStats.HealingRange = 120f;
                    break;
            }

            return baseStats;
        }

        private async Task AddStarterItemsAsync(Ship ship, ShipType type)
        {
            // Taş Güllesi (120001) ekle
            var stoneAmmo = await context.Items.FirstOrDefaultAsync(i => i.Code == 120001);
            if (stoneAmmo != null)
            {
                // Unified Inventory sistemine uygun ekleme
                var ammoItem = new InventoryItem(ship.Id, 120001, 100)
                {
                    Location = ItemLocation.AmmoSlot, // Direkt cephane slotuna
                    SlotIndex = 0,
                    IsEquipped = true
                };
                ship.Inventory.Add(ammoItem);

                // Geminin aktif güllesini ayarla (Entity'de bu property varsa)
                // ship.SetActiveCannonball(120001); 
            }
        }
    }
}