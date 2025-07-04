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

        // Crew Categories - 13xxxx
        public const int CREW_BASIC = 130000;      // Temel crew'lar (Tier 1-2)
        public const int CREW_ADVANCED = 131000;   // Gelişmiş crew'lar (Tier 3-4)
        public const int CREW_LEGENDARY = 132000;  // Efsanevi crew'lar (Tier 5)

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
            else if (code >= 130000 && code < 133000)
            {
                return "Crew";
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
        // Yaygın Gülleler (120001-120099)
        public const int STONE_CANNONBALL = 120001;     // Taş güllesi
        public const int IRON_CANNONBALL = 120002;      // Demir gülle

        // Nadir Gülleler (121001-121099)
        public const int ARMOR_PIERCING = 121001;       // Zırh delici gülle
        public const int CHAIN_SHOT = 121002;           // Zincir güllesi
        public const int POISON_BALL = 121003;          // Zehirli gülle
        public const int FIRE_BALL = 121004;            // Alevli güllesi
        public const int ICE_BALL = 121005;             // Buz güllesi
        public const int SHOCK_BALL = 121006;           // Şok güllesi
        public const int MYSTIC_BALL = 121007;          // Mistik gülle
        public const int LIGHT_BALL = 121008;           // Işık güllesi
        public const int DARK_BALL = 121009;            // Karanlık gülle

        // Efsane Gülleler (122001-122099)
        public const int SPIKED_BALL = 122001;          // Çivili Gülle
        public const int DEVASTATING_BALL = 122002;     // Mahvedici gülle
        public const int SHRAPNEL_BALL = 122003;        // Şarapnel

        /// <summary>
        /// Code'a göre Unity prefab path'ini döner
        /// </summary>
        public static string GetPrefabPath(int code)
        {
            switch (code)
            {
                case STONE_CANNONBALL:
                    return "Prefabs/Cannonballs/StoneCannonball";
                case IRON_CANNONBALL:
                    return "Prefabs/Cannonballs/IronCannonball";

                case ARMOR_PIERCING:
                    return "Prefabs/Cannonballs/ArmorPiercing";
                case CHAIN_SHOT:
                    return "Prefabs/Cannonballs/ChainShot";
                case POISON_BALL:
                    return "Prefabs/Cannonballs/PoisonBall";
                case FIRE_BALL:
                    return "Prefabs/Cannonballs/FireBall";
                case ICE_BALL:
                    return "Prefabs/Cannonballs/IceBall";
                case SHOCK_BALL:
                    return "Prefabs/Cannonballs/ShockBall";
                case MYSTIC_BALL:
                    return "Prefabs/Cannonballs/MysticBall";
                case LIGHT_BALL:
                    return "Prefabs/Cannonballs/LightBall";
                case DARK_BALL:
                    return "Prefabs/Cannonballs/DarkBall";

                case SPIKED_BALL:
                    return "Prefabs/Cannonballs/SpikedBall";
                case DEVASTATING_BALL:
                    return "Prefabs/Cannonballs/DevastatingBall";
                case SHRAPNEL_BALL:
                    return "Prefabs/Cannonballs/ShrapnelBall";

                default:
                    return "Prefabs/Cannonballs/Default";
            }
        }

        /// <summary>
        /// Code'a göre projectile prefab path'ini döner
        /// </summary>
        public static string GetProjectilePrefabPath(int code)
        {
            switch (code)
            {
                case STONE_CANNONBALL:
                    return "Prefabs/Projectiles/StoneCannonballProjectile";
                case IRON_CANNONBALL:
                    return "Prefabs/Projectiles/IronCannonballProjectile";

                case ARMOR_PIERCING:
                    return "Prefabs/Projectiles/ArmorPiercingProjectile";
                case CHAIN_SHOT:
                    return "Prefabs/Projectiles/ChainShotProjectile";
                case POISON_BALL:
                    return "Prefabs/Projectiles/PoisonBallProjectile";
                case FIRE_BALL:
                    return "Prefabs/Projectiles/FireBallProjectile";
                case ICE_BALL:
                    return "Prefabs/Projectiles/IceBallProjectile";
                case SHOCK_BALL:
                    return "Prefabs/Projectiles/ShockBallProjectile";
                case MYSTIC_BALL:
                    return "Prefabs/Projectiles/MysticBallProjectile";
                case LIGHT_BALL:
                    return "Prefabs/Projectiles/LightBallProjectile";
                case DARK_BALL:
                    return "Prefabs/Projectiles/DarkBallProjectile";

                case SPIKED_BALL:
                    return "Prefabs/Projectiles/SpikedBallProjectile";
                case DEVASTATING_BALL:
                    return "Prefabs/Projectiles/DevastatingBallProjectile";
                case SHRAPNEL_BALL:
                    return "Prefabs/Projectiles/ShrapnelBallProjectile";

                default:
                    return "Prefabs/Projectiles/DefaultProjectile";
            }
        }

        /// <summary>
        /// Code'a göre icon path'ini döner
        /// </summary>
        public static string GetIconPath(int code)
        {
            switch (code)
            {
                case STONE_CANNONBALL:
                    return "Icons/Cannonballs/StoneCannonball";
                case IRON_CANNONBALL:
                    return "Icons/Cannonballs/IronCannonball";

                case ARMOR_PIERCING:
                    return "Icons/Cannonballs/ArmorPiercing";
                case CHAIN_SHOT:
                    return "Icons/Cannonballs/ChainShot";
                case POISON_BALL:
                    return "Icons/Cannonballs/PoisonBall";
                case FIRE_BALL:
                    return "Icons/Cannonballs/FireBall";
                case ICE_BALL:
                    return "Icons/Cannonballs/IceBall";
                case SHOCK_BALL:
                    return "Icons/Cannonballs/ShockBall";
                case MYSTIC_BALL:
                    return "Icons/Cannonballs/MysticBall";
                case LIGHT_BALL:
                    return "Icons/Cannonballs/LightBall";
                case DARK_BALL:
                    return "Icons/Cannonballs/DarkBall";

                case SPIKED_BALL:
                    return "Icons/Cannonballs/SpikedBall";
                case DEVASTATING_BALL:
                    return "Icons/Cannonballs/DevastatingBall";
                case SHRAPNEL_BALL:
                    return "Icons/Cannonballs/ShrapnelBall";

                default:
                    return "Icons/Cannonballs/Default";
            }
        }

        /// <summary>
        /// Code'a göre gülle adını döner
        /// </summary>
        public static string GetCannonballName(int code)
        {
            switch (code)
            {
                case STONE_CANNONBALL:
                    return "Taş güllesi";
                case IRON_CANNONBALL:
                    return "Demir gülle";

                case ARMOR_PIERCING:
                    return "Zırh delici gülle";
                case CHAIN_SHOT:
                    return "Zincir güllesi";
                case POISON_BALL:
                    return "Zehirli gülle";
                case FIRE_BALL:
                    return "Alevli güllesi";
                case ICE_BALL:
                    return "Buz güllesi";
                case SHOCK_BALL:
                    return "Şok güllesi";
                case MYSTIC_BALL:
                    return "Mistik gülle";
                case LIGHT_BALL:
                    return "Işık güllesi";
                case DARK_BALL:
                    return "Karanlık gülle";

                case SPIKED_BALL:
                    return "Çivili Gülle";
                case DEVASTATING_BALL:
                    return "Mahvedici gülle";
                case SHRAPNEL_BALL:
                    return "Şarapnel";

                default:
                    return "Bilinmeyen gülle";
            }
        }

        /// <summary>
        /// Code'a göre nadirlik seviyesi döner
        /// </summary>
        public static string GetRarityLevel(int code)
        {
            switch (code)
            {
                case STONE_CANNONBALL:
                case IRON_CANNONBALL:
                    return "Yaygın";
                
                case ARMOR_PIERCING:
                case CHAIN_SHOT:
                case POISON_BALL:
                case FIRE_BALL:
                case ICE_BALL:
                case SHOCK_BALL:
                case MYSTIC_BALL:
                case LIGHT_BALL:
                case DARK_BALL:
                    return "Nadir";
                
                case SPIKED_BALL:
                case DEVASTATING_BALL:
                case SHRAPNEL_BALL:
                    return "Efsane";
                
                default:
                    return "Bilinmeyen";
            }
        }
    }

    /// <summary>
    /// Crew tipleri için özel code'lar
    /// Role ve Tier kombinasyonlarını temsil eder
    /// </summary>
    public static class CrewCodes
    {
        #region Gunner - Topçu (130001-130050)
        public const int GUNNER_NOVICE = 130001;        // Acemi Topçu
        public const int GUNNER_EXPERIENCED = 130002;   // Deneyimli Topçu
        public const int GUNNER_EXPERT = 131001;        // Uzman Topçu
        public const int GUNNER_MASTER = 131002;        // Usta Topçu
        public const int GUNNER_LEGENDARY = 132001;     // Efsanevi Topçu
        #endregion

        #region Engineer - Mühendis (130011-130060)
        public const int ENGINEER_NOVICE = 130011;      // Acemi Mühendis
        public const int ENGINEER_EXPERIENCED = 130012; // Deneyimli Mühendis
        public const int ENGINEER_EXPERT = 131011;      // Uzman Mühendis
        public const int ENGINEER_MASTER = 131012;      // Usta Mühendis
        public const int ENGINEER_LEGENDARY = 132011;   // Efsanevi Mühendis
        #endregion

        #region Doctor - Doktor (130021-130070)
        public const int DOCTOR_NOVICE = 130021;        // Acemi Doktor
        public const int DOCTOR_EXPERIENCED = 130022;   // Deneyimli Doktor
        public const int DOCTOR_EXPERT = 131021;        // Uzman Doktor
        public const int DOCTOR_MASTER = 131022;        // Usta Doktor
        public const int DOCTOR_LEGENDARY = 132021;     // Efsanevi Doktor
        #endregion

        #region Cook - Aşçı (130031-130080)
        public const int COOK_NOVICE = 130031;          // Acemi Aşçı
        public const int COOK_EXPERIENCED = 130032;     // Deneyimli Aşçı
        public const int COOK_EXPERT = 131031;          // Uzman Aşçı
        public const int COOK_MASTER = 131032;          // Usta Aşçı
        public const int COOK_LEGENDARY = 132031;       // Efsanevi Aşçı
        #endregion

        #region Navigator - Seyir Subayı (130041-130090)
        public const int NAVIGATOR_NOVICE = 130041;     // Acemi Seyir Subayı
        public const int NAVIGATOR_EXPERIENCED = 130042; // Deneyimli Seyir Subayı
        public const int NAVIGATOR_EXPERT = 131041;     // Uzman Seyir Subayı
        public const int NAVIGATOR_MASTER = 131042;     // Usta Seyir Subayı
        public const int NAVIGATOR_LEGENDARY = 132041;  // Efsanevi Seyir Subayı
        #endregion

        #region Carpenter - Marangoz (130051-130100)
        public const int CARPENTER_NOVICE = 130051;     // Acemi Marangoz
        public const int CARPENTER_EXPERIENCED = 130052; // Deneyimli Marangoz
        public const int CARPENTER_EXPERT = 131051;     // Uzman Marangoz
        public const int CARPENTER_MASTER = 131052;     // Usta Marangoz
        public const int CARPENTER_LEGENDARY = 132051;  // Efsanevi Marangoz
        #endregion

        #region Lookout - Gözetlemeçi (130061-130110)
        public const int LOOKOUT_NOVICE = 130061;       // Acemi Gözetlemeçi
        public const int LOOKOUT_EXPERIENCED = 130062;  // Deneyimli Gözetlemeçi
        public const int LOOKOUT_EXPERT = 131061;       // Uzman Gözetlemeçi
        public const int LOOKOUT_MASTER = 131062;       // Usta Gözetlemeçi
        public const int LOOKOUT_LEGENDARY = 132061;    // Efsanevi Gözetlemeçi
        #endregion

        #region Quartermaster - Levazımcı (130071-130120)
        public const int QUARTERMASTER_NOVICE = 130071;     // Acemi Levazımcı
        public const int QUARTERMASTER_EXPERIENCED = 130072; // Deneyimli Levazımcı
        public const int QUARTERMASTER_EXPERT = 131071;     // Uzman Levazımcı
        public const int QUARTERMASTER_MASTER = 131072;     // Usta Levazımcı
        public const int QUARTERMASTER_LEGENDARY = 132071;  // Efsanevi Levazımcı
        #endregion

        #region Sailor - Denizci (130081-130130)
        public const int SAILOR_NOVICE = 130081;        // Acemi Denizci
        public const int SAILOR_EXPERIENCED = 130082;   // Deneyimli Denizci
        public const int SAILOR_EXPERT = 131081;        // Uzman Denizci
        public const int SAILOR_MASTER = 131082;        // Usta Denizci
        public const int SAILOR_LEGENDARY = 132081;     // Efsanevi Denizci
        #endregion

        #region Captain - Kaptan (132091-132095) - Sadece yüksek tier'lar
        public const int CAPTAIN_EXPERT = 131091;       // Uzman Kaptan
        public const int CAPTAIN_MASTER = 131092;       // Usta Kaptan
        public const int CAPTAIN_LEGENDARY = 132091;    // Efsanevi Kaptan
        #endregion

        #region FirstMate - Birinci Subay (131101-131105)
        public const int FIRSTMATE_EXPERIENCED = 130101; // Deneyimli Birinci Subay
        public const int FIRSTMATE_EXPERT = 131101;     // Uzman Birinci Subay
        public const int FIRSTMATE_MASTER = 131102;     // Usta Birinci Subay
        public const int FIRSTMATE_LEGENDARY = 132101;  // Efsanevi Birinci Subay
        #endregion

        #region Surgeon - Cerrah (131111-131115) - Özel pozisyon
        public const int SURGEON_EXPERT = 131111;       // Uzman Cerrah
        public const int SURGEON_MASTER = 131112;       // Usta Cerrah
        public const int SURGEON_LEGENDARY = 132111;    // Efsanevi Cerrah
        #endregion

        /// <summary>
        /// Code'a göre crew adını döner
        /// </summary>
        public static string GetCrewName(int code)
        {
            switch (code)
            {
                // Gunner
                case GUNNER_NOVICE:
                    return "Acemi Topçu";
                case GUNNER_EXPERIENCED:
                    return "Deneyimli Topçu";
                case GUNNER_EXPERT:
                    return "Uzman Topçu";
                case GUNNER_MASTER:
                    return "Usta Topçu";
                case GUNNER_LEGENDARY:
                    return "Efsanevi Topçu";

                // Engineer
                case ENGINEER_NOVICE:
                    return "Acemi Mühendis";
                case ENGINEER_EXPERIENCED:
                    return "Deneyimli Mühendis";
                case ENGINEER_EXPERT:
                    return "Uzman Mühendis";
                case ENGINEER_MASTER:
                    return "Usta Mühendis";
                case ENGINEER_LEGENDARY:
                    return "Efsanevi Mühendis";

                // Doctor
                case DOCTOR_NOVICE:
                    return "Acemi Doktor";
                case DOCTOR_EXPERIENCED:
                    return "Deneyimli Doktor";
                case DOCTOR_EXPERT:
                    return "Uzman Doktor";
                case DOCTOR_MASTER:
                    return "Usta Doktor";
                case DOCTOR_LEGENDARY:
                    return "Efsanevi Doktor";

                // Cook
                case COOK_NOVICE:
                    return "Acemi Aşçı";
                case COOK_EXPERIENCED:
                    return "Deneyimli Aşçı";
                case COOK_EXPERT:
                    return "Uzman Aşçı";
                case COOK_MASTER:
                    return "Usta Aşçı";
                case COOK_LEGENDARY:
                    return "Efsanevi Aşçı";

                // Navigator
                case NAVIGATOR_NOVICE:
                    return "Acemi Seyir Subayı";
                case NAVIGATOR_EXPERIENCED:
                    return "Deneyimli Seyir Subayı";
                case NAVIGATOR_EXPERT:
                    return "Uzman Seyir Subayı";
                case NAVIGATOR_MASTER:
                    return "Usta Seyir Subayı";
                case NAVIGATOR_LEGENDARY:
                    return "Efsanevi Seyir Subayı";

                // Carpenter
                case CARPENTER_NOVICE:
                    return "Acemi Marangoz";
                case CARPENTER_EXPERIENCED:
                    return "Deneyimli Marangoz";
                case CARPENTER_EXPERT:
                    return "Uzman Marangoz";
                case CARPENTER_MASTER:
                    return "Usta Marangoz";
                case CARPENTER_LEGENDARY:
                    return "Efsanevi Marangoz";

                // Lookout
                case LOOKOUT_NOVICE:
                    return "Acemi Gözetlemeçi";
                case LOOKOUT_EXPERIENCED:
                    return "Deneyimli Gözetlemeçi";
                case LOOKOUT_EXPERT:
                    return "Uzman Gözetlemeçi";
                case LOOKOUT_MASTER:
                    return "Usta Gözetlemeçi";
                case LOOKOUT_LEGENDARY:
                    return "Efsanevi Gözetlemeçi";

                // Quartermaster
                case QUARTERMASTER_NOVICE:
                    return "Acemi Levazımcı";
                case QUARTERMASTER_EXPERIENCED:
                    return "Deneyimli Levazımcı";
                case QUARTERMASTER_EXPERT:
                    return "Uzman Levazımcı";
                case QUARTERMASTER_MASTER:
                    return "Usta Levazımcı";
                case QUARTERMASTER_LEGENDARY:
                    return "Efsanevi Levazımcı";

                // Sailor
                case SAILOR_NOVICE:
                    return "Acemi Denizci";
                case SAILOR_EXPERIENCED:
                    return "Deneyimli Denizci";
                case SAILOR_EXPERT:
                    return "Uzman Denizci";
                case SAILOR_MASTER:
                    return "Usta Denizci";
                case SAILOR_LEGENDARY:
                    return "Efsanevi Denizci";

                // Captain
                case CAPTAIN_EXPERT:
                    return "Uzman Kaptan";
                case CAPTAIN_MASTER:
                    return "Usta Kaptan";
                case CAPTAIN_LEGENDARY:
                    return "Efsanevi Kaptan";

                // FirstMate
                case FIRSTMATE_EXPERIENCED:
                    return "Deneyimli Birinci Subay";
                case FIRSTMATE_EXPERT:
                    return "Uzman Birinci Subay";
                case FIRSTMATE_MASTER:
                    return "Usta Birinci Subay";
                case FIRSTMATE_LEGENDARY:
                    return "Efsanevi Birinci Subay";

                // Surgeon
                case SURGEON_EXPERT:
                    return "Uzman Cerrah";
                case SURGEON_MASTER:
                    return "Usta Cerrah";
                case SURGEON_LEGENDARY:
                    return "Efsanevi Cerrah";

                default:
                    return "Bilinmeyen Crew";
            }
        }

        /// <summary>
        /// Code'a göre crew tier'ını döner
        /// </summary>
        public static int GetCrewTier(int code)
        {
            if (code >= 130001 && code <= 130999)
                return 1; // Novice
            if (code >= 130001 && code <= 130999 && code % 10 == 2)
                return 2; // Experienced
            if (code >= 131001 && code <= 131999)
                return 3; // Expert
            if (code >= 131001 && code <= 131999 && code % 10 == 2)
                return 4; // Master
            if (code >= 132001 && code <= 132999)
                return 5; // Legendary

            return 1; // Default
        }
    }
}