using System.Text.Json;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Data;

public static class ItemSeeder
{
    public static async Task SeedCannonballs(GameDbContext context)
    {
        // 1. Check if cannonballs are already seeded in Items table
        var existingCannonball = await context.Items.FirstOrDefaultAsync(i => i.Type == ItemType.Cannonball);
        if (existingCannonball != null)
        {
            return; // Already seeded
        }

        // 2. Define the raw data (as provided in the prompt)
        var cannonballData = new List<(int Id, int Code, string Name, string Description, int BaseDamage, float RangeBonus, float AccuracyBonus, float CriticalChanceBonus, int PurchasePrice, int SellPrice, int RequiredLevel, int Rarity, int MaxStackSize, int Weight, string SpecialEffectsJson)>
        {
            (1, 120001, "Taş Güllesi", "Temel taş güllesi, düşük hasarlı ama ucuz", 40, 0, 0, 0, 50, 25, 1, 0, 100, 1, "{\"impactEffect\": \"stone_impact\", \"trailEffect\": \"stone_trail\"}"),
            (2, 120002, "Demir Gülle", "Standart demir gülle, orta hasarlı", 60, 0, 0, 0, 100, 50, 1, 0, 100, 2, "{\"impactEffect\": \"iron_impact\", \"trailEffect\": \"iron_trail\"}"),
            (3, 121001, "Zırh Delici Gülle", "Zırh delici özelliği olan gülle, yüksek hasar", 80, 5, 2, 0, 200, 100, 5, 2, 50, 3, "{\"impactEffect\": \"armor_pierce_impact\", \"trailEffect\": \"piercing_trail\", \"armorPiercing\": 25}"),
            (4, 121002, "Zincir Güllesi", "Yelkenlere ve tayfaya ekstra hasar veren zincir güllesi", 70, 10, 3, 0, 250, 125, 6, 2, 40, 4, "{\"impactEffect\": \"chain_impact\", \"trailEffect\": \"chain_trail\", \"sailDamage\": 50, \"crewDamage\": 30}"),
            (5, 121003, "Zehirli Gülle", "Zehir hasarı veren gülle, sürekli hasar verir", 55, 0, 4, 0, 280, 140, 7, 2, 35, 3, "{\"impactEffect\": \"poison_cloud\", \"trailEffect\": \"poison_trail\", \"poisonDamage\": 15, \"poisonDuration\": 8}"),
            (6, 121004, "Alevli Gülle", "Sürekli ateş hasarı veren alevli gülle", 65, 5, 5, 0, 300, 150, 8, 2, 30, 3, "{\"impactEffect\": \"fire_explosion\", \"trailEffect\": \"fire_trail\", \"burnDamage\": 20, \"burnDuration\": 5}"),
            (7, 121005, "Buz Güllesi", "Dondurucu gülle, düşmanı yavaşlatır", 50, 0, 3, 0, 260, 130, 6, 2, 40, 2, "{\"impactEffect\": \"ice_explosion\", \"trailEffect\": \"ice_trail\", \"slowEffect\": 50, \"slowDuration\": 6}"),
            (8, 121006, "Şok Güllesi", "Elektrik hasarı veren ve zincir etkisi olan gülle", 75, 0, 8, 0, 400, 200, 10, 2, 25, 2, "{\"impactEffect\": \"shock_explosion\", \"trailEffect\": \"lightning_trail\", \"chainTargets\": 3, \"chainDamage\": 30}"),
            (9, 121007, "Mistik Gülle", "Büyülü gülle, mana hasarı verir", 70, 8, 6, 0, 350, 175, 9, 2, 30, 2, "{\"impactEffect\": \"mystic_explosion\", \"trailEffect\": \"mystic_trail\", \"manaDrain\": 30, \"magicDamage\": 25}"),
            (10, 121008, "Işık Güllesi", "Kutsal gülle, karanlık yaratıklara ekstra hasar", 65, 12, 8, 0, 380, 190, 11, 2, 25, 2, "{\"impactEffect\": \"holy_explosion\", \"trailEffect\": \"light_trail\", \"holyDamage\": 40, \"blindEffect\": 3}"),
            (11, 121009, "Karanlık Gülle", "Kara büyü güllesi, can emerek hasarını artırır", 75, 5, 10, 0, 420, 210, 12, 2, 20, 3, "{\"impactEffect\": \"dark_explosion\", \"trailEffect\": \"shadow_trail\", \"lifeDrain\": 20, \"curseEffect\": 5}"),
            (12, 122001, "Çivili Gülle", "Çivili yüzey ile kritik hasarı artıran gülle", 90, 5, 15, 0, 600, 300, 15, 3, 20, 4, "{\"impactEffect\": \"spike_explosion\", \"trailEffect\": \"spike_trail\", \"bleedDamage\": 25, \"bleedDuration\": 8}"),
            (13, 122002, "Mahvedici Gülle", "Efsanevi güç ile çok yüksek hasar veren gülle", 150, 20, 20, 0, 800, 400, 18, 3, 15, 5, "{\"impactEffect\": \"devastation_explosion\", \"trailEffect\": \"devastation_trail\", \"areaDamage\": 80, \"areaRadius\": 12}"),
            (14, 122003, "Şarapnel Güllesi", "Patlama anında çok sayıda parçacığa ayrılan gülle", 110, 0, 12, 0, 700, 350, 16, 3, 18, 4, "{\"impactEffect\": \"shrapnel_explosion\", \"trailEffect\": \"metal_trail\", \"fragments\": 15, \"spreadRadius\": 10}")
        };

        // 3. Create Item entities
        foreach (var data in cannonballData)
        {
            // Parse SpecialEffectsJson
            var specialEffects = JsonSerializer.Deserialize<Dictionary<string, object>>(data.SpecialEffectsJson) ?? new Dictionary<string, object>();

            // Merge stats into properties
            var properties = new Dictionary<string, object>(specialEffects)
            {
                { "baseDamage", data.BaseDamage },
                { "rangeBonus", data.RangeBonus },
                { "accuracyBonus", data.AccuracyBonus },
                { "criticalChanceBonus", data.CriticalChanceBonus }
            };

            var item = Item.CreateCannonball(
                data.Name,
                data.Description,
                data.BaseDamage,
                data.MaxStackSize,
                (ItemRarity)data.Rarity,
                data.Weight
            );

            // Update specific fields that might differ from factory defaults
            item.UpdateCode(data.Code);
            item.UpdatePrices(data.SellPrice, data.PurchasePrice);
            
            // Set merged properties
            item.SetProperties(properties);

            await context.Items.AddAsync(item);
        }

        await context.SaveChangesAsync();
    }
}