using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs.DTOs
{
    public class ShipStatDto
    {
        public string StatName { get; set; }
        public float BaseValue { get; set; }
        public float PerLevelValue { get; set; }
        public float MaxValue { get; set; }
    }

    public class ShipStatDefinitionDto
    {
        // Stat değerlerinin açıklamaları ve varsayılan değerleri
        public Dictionary<string, StatDefinition> StatDefinitions { get; set; } =
            new Dictionary<string, StatDefinition>();
    }

    public class StatDefinition
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public float DefaultBaseValue { get; set; }
        public float DefaultPerLevelValue { get; set; }
        public float DefaultMaxValue { get; set; }
        public string Unit { get; set; } // Örneğin: "%", "birim", "saniye"
        public bool IsPercentage { get; set; }
    }
}