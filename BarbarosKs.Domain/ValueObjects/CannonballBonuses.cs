namespace BarbarosKs.Domain.ValueObjects
{
    /// <summary>
    /// Aktif güllenin sağladığı bonusları içeren value object
    /// </summary>
    public class CannonballBonuses
    {
        /// <summary>
        /// Gülle tarafından sağlanan ekstra hasar
        /// </summary>
        public int DamageBonus { get; set; } = 0;

        /// <summary>
        /// Gülle tarafından sağlanan menzil bonusu
        /// </summary>
        public float RangeBonus { get; set; } = 0f;

        /// <summary>
        /// Gülle tarafından sağlanan doğruluk bonusu (%)
        /// </summary>
        public float AccuracyBonus { get; set; } = 0f;

        /// <summary>
        /// Gülle tarafından sağlanan kritik şans bonusu (%)
        /// </summary>
        public float CriticalChanceBonus { get; set; } = 0f;

        /// <summary>
        /// Aktif güllenin adı
        /// </summary>
        public string CannonballType { get; set; } = "None";

        /// <summary>
        /// Kalan gülle sayısı
        /// </summary>
        public int RemainingCount { get; set; } = 0;

        /// <summary>
        /// Gülle mevcut mu?
        /// </summary>
        public bool HasCannonball => RemainingCount > 0;

        /// <summary>
        /// Toplam combat bonus değerini hesaplar (debug için)
        /// </summary>
        public float GetTotalCombatValue()
        {
            return DamageBonus + (RangeBonus * 0.5f) + (AccuracyBonus * 2f) + (CriticalChanceBonus * 3f);
        }

        /// <summary>
        /// Gülle bilgilerini string formatında döner
        /// </summary>
        public override string ToString()
        {
            if (!HasCannonball)
                return "No cannonball equipped";

            return $"{CannonballType} (x{RemainingCount}) - Damage: +{DamageBonus}, Range: +{RangeBonus}m, Accuracy: +{AccuracyBonus}%, Critical: +{CriticalChanceBonus}%";
        }
    }
} 