using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarbarosKs.Domain.Entities
{
    // Basit Loot sistemi
    public class LootTable
    {
        [Key] public int Id { get; set; }
        [Required] public string Name { get; set; } = string.Empty; // Örn: "SloopLoot", "KrakenLoot"

        [Required] public string LootDataJson { get; set; } = "[]"; 
        // JSON yapısı: [{ "ItemCode": 120001, "Chance": 0.5, "Min": 1, "Max": 5 }, ...]
        // Complex logic service katmanında handle edilir.
    }
}
