using System;
using System.Text.Json;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Domain.Factories
{
    public static class ItemFactory
    {
        public static T? ParseProperties<T>(string? json) where T : ItemPropertiesBase
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                return null;
            }
        }

        public static CannonballProperties GetCannonballProperties(Item item)
        {
            if (item.Type != ItemType.Cannonball) return new CannonballProperties();
            return ParseProperties<CannonballProperties>(item.PropertiesJson) ?? new CannonballProperties();
        }

        public static EquipmentProperties GetEquipmentProperties(Item item)
        {
            if (item.Type != ItemType.Equipment) return new EquipmentProperties();
            return ParseProperties<EquipmentProperties>(item.PropertiesJson) ?? new EquipmentProperties();
        }

        public static ConsumableProperties GetConsumableProperties(Item item)
        {
             if (item.Type != ItemType.Consumable) return new ConsumableProperties();
             return ParseProperties<ConsumableProperties>(item.PropertiesJson) ?? new ConsumableProperties();
        }
    }
}
