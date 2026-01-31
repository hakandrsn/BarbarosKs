
namespace BarbarosKs.Domain.ValueObjects
{
    public struct StatBonus
    {
        public float Flat { get; set; }
        public float Percentage { get; set; } // 0.10 means 10%

        public StatBonus(float flat, float percentage)
        {
            Flat = flat;
            Percentage = percentage;
        }

        public static StatBonus operator +(StatBonus a, StatBonus b)
        {
            return new StatBonus(a.Flat + b.Flat, a.Percentage + b.Percentage);
        }

        public float ApplyToBase(float baseValue)
        {
            return (baseValue + Flat) * (1 + Percentage);
        }
    }
}
