using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Shared.V2DTOs
{
    public class ItemDto
    {
        // --- KİMLİK ---
        public int Code { get; set; }           // 120001
        public string Name { get; set; }        // Taş Güllesi
        public string Description { get; set; } // Açıklama
        public ItemType Type { get; set; }      // Cannonball
        public ItemRarity Rarity { get; set; }  // Common

        // --- EKONOMİ ---
        public int BuyPrice { get; set; }
        public int SellPrice { get; set; }
        public int MaxStackSize { get; set; }   // 100
        public int Weight { get; set; }         // 1
        public int RequiredLevel { get; set; }

        // --- GÖRSEL ---
        public string IconName { get; set; }    // UI İkonu

        // --- TÜM ÖZEL VERİLER ---
        // Backend'deki JSON kolonu buraya otomatik maplenecek.
        public ItemPropertiesDto Properties { get; set; } 
    }
}