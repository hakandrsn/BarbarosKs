using System;

namespace BarbarosKs.Shared.Constants
{
    public static class ExperienceCurve
    {
        /// <summary>
        /// Belirli bir seviyeye ulaşmak için gereken toplam XP miktarını hesaplar.
        /// Formül: BaseXP * (Level-1)^Exponant
        /// </summary>
        public static long GetXpRequiredForLevel(int level)
        {
            if (level <= 1) return 0;
            // Örnek basit bir eğri: 1000 * (L-1)^2
            // L2: 1000
            // L3: 4000
            // L10: 81000
            return (long)(1000 * Math.Pow(level - 1, 2));
        }

        public static int GetLevelFromXp(long currentXp)
        {
            if (currentXp <= 0) return 1;
            // Tersi: Level = 1 + Sqrt(XP / 1000)
            int level = 1 + (int)Math.Sqrt(currentXp / 1000.0);
            return Math.Min(level, GameConstants.MaxLevel);
        }
    }
}
