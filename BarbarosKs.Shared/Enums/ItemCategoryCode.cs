namespace BarbarosKs.Shared.Enums
{
    /// <summary>
    /// Item kategorilerinin code prefix'lerini tanımlar
    /// Unity prefab'larıyla eşleştirme için kullanılır
    /// </summary>
    public static class ItemCategoryCode
    {
        // Cannonball Categories - 12xxxx
        public const int CANNONBALL_STANDARD = 120000;
        public const int CANNONBALL_SPECIAL = 121000;
        public const int CANNONBALL_LEGENDARY = 122000;

        // Ship Parts - 37xxxx  
        public const int DECK_PARTS = 370000;
        public const int HULL_PARTS = 371000;
        public const int SAIL_PARTS = 372000;

        // Weapons - 11xxxx
        public const int CANNONS = 110000;
        public const int MELEE_WEAPONS = 111000;
        public const int SIEGE_WEAPONS = 112000;

        // Equipment - 25xxxx
        public const int ARMOR = 250000;
        public const int ACCESSORIES = 251000;
        public const int TOOLS = 252000;

        // Resources - 41xxxx
        public const int MATERIALS = 410000;
        public const int CONSUMABLES = 411000;
        public const int TREASURES = 412000;

        // Special Items - 99xxxx
        public const int QUEST_ITEMS = 990000;
        public const int EVENT_ITEMS = 991000;
        public const int ADMIN_ITEMS = 999000;

        /// <summary>
        /// Kategori code'una göre tanımlayıcı isim döner
        /// </summary>
        public static string GetCategoryName(int code)
        {
            if (code >= 120000 && code < 123000)
            {
                return "Cannonball";
            }
            else if (code >= 370000 && code < 373000)
            {
                return "Ship Parts";
            }
            else if (code >= 110000 && code < 113000)
            {
                return "Weapons";
            }
            else if (code >= 250000 && code < 253000)
            {
                return "Equipment";
            }
            else if (code >= 410000 && code < 413000)
            {
                return "Resources";
            }
            else if (code >= 990000 && code < 1000000)
            {
                return "Special Items";
            }
            else
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Kategori için sonraki sıra numarasını üretir
        /// </summary>
        public static int GenerateNextCode(int categoryBase, int currentMaxCode)
        {
            if (currentMaxCode < categoryBase)
                return categoryBase + 1;

            return currentMaxCode + 1;
        }
    }

    /// <summary>
    /// Cannonball için özel code'lar
    /// Unity prefab naming ile uyumlu
    /// </summary>
    public static class CannonballCodes
    {
        // Standard Cannonballs (120001-120099)
        public const int STANDARD_IRON = 120001;
        public const int STANDARD_STEEL = 120002;
        public const int STANDARD_BRONZE = 120003;

        // Heavy Cannonballs (120101-120199)
        public const int HEAVY_IRON = 120101;
        public const int HEAVY_STEEL = 120102;
        public const int ARMOR_PIERCING = 120103;

        // Special Effect Cannonballs (121001-121099)
        public const int INCENDIARY = 121001;
        public const int EXPLOSIVE = 121002;
        public const int SHRAPNEL = 121003;
        public const int LIGHTNING = 121004;
        public const int ICE = 121005;
        public const int POISON = 121006;

        // Legendary Cannonballs (122001-122099)
        public const int DRAGONS_BREATH = 122001;
        public const int KRAKEN_BANE = 122002;
        public const int STORM_CALLER = 122003;
        public const int SOUL_REAPER = 122004;

        /// <summary>
        /// Code'a göre Unity prefab path'ini döner
        /// </summary>
        public static string GetPrefabPath(int code)
        {
            return code switch
            {
                STANDARD_IRON => "Prefabs/Cannonballs/StandardIron",
                STANDARD_STEEL => "Prefabs/Cannonballs/StandardSteel",
                STANDARD_BRONZE => "Prefabs/Cannonballs/StandardBronze",

                HEAVY_IRON => "Prefabs/Cannonballs/HeavyIron",
                HEAVY_STEEL => "Prefabs/Cannonballs/HeavySteel",
                ARMOR_PIERCING => "Prefabs/Cannonballs/ArmorPiercing",

                INCENDIARY => "Prefabs/Cannonballs/Incendiary",
                EXPLOSIVE => "Prefabs/Cannonballs/Explosive",
                SHRAPNEL => "Prefabs/Cannonballs/Shrapnel",
                LIGHTNING => "Prefabs/Cannonballs/Lightning",
                ICE => "Prefabs/Cannonballs/Ice",
                POISON => "Prefabs/Cannonballs/Poison",

                DRAGONS_BREATH => "Prefabs/Cannonballs/DragonsBreath",
                KRAKEN_BANE => "Prefabs/Cannonballs/KrakenBane",
                STORM_CALLER => "Prefabs/Cannonballs/StormCaller",
                SOUL_REAPER => "Prefabs/Cannonballs/SoulReaper",

                _ => "Prefabs/Cannonballs/Default"
            };
        }

        /// <summary>
        /// Code'a göre projectile prefab path'ini döner
        /// </summary>
        public static string GetProjectilePrefabPath(int code)
        {
            return code switch
            {
                STANDARD_IRON => "Prefabs/Projectiles/StandardIronProjectile",
                STANDARD_STEEL => "Prefabs/Projectiles/StandardSteelProjectile",
                STANDARD_BRONZE => "Prefabs/Projectiles/StandardBronzeProjectile",

                HEAVY_IRON => "Prefabs/Projectiles/HeavyIronProjectile",
                HEAVY_STEEL => "Prefabs/Projectiles/HeavySteelProjectile",
                ARMOR_PIERCING => "Prefabs/Projectiles/ArmorPiercingProjectile",

                INCENDIARY => "Prefabs/Projectiles/IncendiaryProjectile",
                EXPLOSIVE => "Prefabs/Projectiles/ExplosiveProjectile",
                SHRAPNEL => "Prefabs/Projectiles/ShrapnelProjectile",
                LIGHTNING => "Prefabs/Projectiles/LightningProjectile",
                ICE => "Prefabs/Projectiles/IceProjectile",
                POISON => "Prefabs/Projectiles/PoisonProjectile",

                DRAGONS_BREATH => "Prefabs/Projectiles/DragonsBreathProjectile",
                KRAKEN_BANE => "Prefabs/Projectiles/KrakenBaneProjectile",
                STORM_CALLER => "Prefabs/Projectiles/StormCallerProjectile",
                SOUL_REAPER => "Prefabs/Projectiles/SoulReaperProjectile",

                _ => "Prefabs/Projectiles/DefaultProjectile"
            };
        }

        /// <summary>
        /// Code'a göre icon path'ini döner
        /// </summary>
        public static string GetIconPath(int code)
        {
            return code switch
            {
                STANDARD_IRON => "Icons/Cannonballs/StandardIron",
                STANDARD_STEEL => "Icons/Cannonballs/StandardSteel",
                STANDARD_BRONZE => "Icons/Cannonballs/StandardBronze",

                HEAVY_IRON => "Icons/Cannonballs/HeavyIron",
                HEAVY_STEEL => "Icons/Cannonballs/HeavySteel",
                ARMOR_PIERCING => "Icons/Cannonballs/ArmorPiercing",

                INCENDIARY => "Icons/Cannonballs/Incendiary",
                EXPLOSIVE => "Icons/Cannonballs/Explosive",
                SHRAPNEL => "Icons/Cannonballs/Shrapnel",
                LIGHTNING => "Icons/Cannonballs/Lightning",
                ICE => "Icons/Cannonballs/Ice",
                POISON => "Icons/Cannonballs/Poison",

                DRAGONS_BREATH => "Icons/Cannonballs/DragonsBreath",
                KRAKEN_BANE => "Icons/Cannonballs/KrakenBane",
                STORM_CALLER => "Icons/Cannonballs/StormCaller",
                SOUL_REAPER => "Icons/Cannonballs/SoulReaper",

                _ => "Icons/Cannonballs/Default"
            };
        }
    }
}