using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Data
{
    /// <summary>
    /// Oyun başlangıcında tüm itemları veritabanına ekler
    /// </summary>
    public static class ItemSeeder
    {
        /// <summary>
        /// Tüm itemları veritabanına ekler
        /// </summary>
        public static async Task SeedItemsAsync(GameDbContext context)
        {
            // Duplicate kod problemini çözmek için mevcut itemları temizle
            await CleanupDuplicateItemsAsync(context);
            
            // Eğer item tablosunda veri varsa seeding yapma
            if (await context.Items.AnyAsync())
            {
                return;
            }

            var items = new List<Item>
            {
                #region Temel Malzemeler (Yaygın)
                Item.CreateMaterial("Odun", "Temel yapı malzemesi. Gemi inşaatı için gerekli.", 500, ItemRarity.Common),
                Item.CreateMaterial("Demir", "Sert metal. Silah ve zırh yapımında kullanılır.", 250, ItemRarity.Common),
                Item.CreateMaterial("Kömür", "Yanıcı mineral. Demircilik için gerekli.", 200, ItemRarity.Common),
                Item.CreateMaterial("Balık Yağı", "Deniz canlılarından elde edilen yağ. Çeşitli işlerde kullanılır.", 100, ItemRarity.Common),
                Item.CreateMaterial("Kireç Taşı", "Beyaz mineral. İnşaat malzemesi.", 300, ItemRarity.Common),
                Item.CreateMaterial("Kılçık", "Balık kemikleri. Ince işlerde kullanılır.", 150, ItemRarity.Common),
                Item.CreateMaterial("Bez", "Basit kumaş. Yelken ve giysi yapımında kullanılır.", 200, ItemRarity.Common),
                Item.CreateMaterial("Ham Keten", "İşlenmemiş keten lifi. Kumaş yapımında kullanılır.", 180, ItemRarity.Common),
                Item.CreateMaterial("Ham Deri", "İşlenmemiş hayvan derisi. Deri üretimi için gerekli.", 120, ItemRarity.Common),

                #endregion

                #region İşlenmiş Malzemeler (Nadir)
                Item.CreateMaterial("Odun Reçinesi", "Odundan elde edilen yapışkan madde. Su geçirmezlik sağlar.", 100, ItemRarity.Uncommon),
                Item.CreateMaterial("Kereste", "İşlenmiş odun parçası. Kaliteli yapı malzemesi.", 300, ItemRarity.Uncommon),
                Item.CreateMaterial("Kontraplak", "Sağlam yapı parçası. Dayanıklı gemi parçaları için.", 150, ItemRarity.Uncommon),
                Item.CreateMaterial("Lamine", "Dekoratif kaplama malzemesi. Şıklık ve güzellik katar.", 80, ItemRarity.Uncommon),
                Item.CreateMaterial("İşlenmiş Yağ", "Rafine edilmiş yağ. Çeşitli crafting işlemlerinde kullanılır.", 60, ItemRarity.Uncommon),
                Item.CreateMaterial("Güverte Cilası", "Gemi güvertesi için özel cila. Dayanıklılık arttırır.", 50, ItemRarity.Uncommon),
                Item.CreateMaterial("Basit Kumaş", "İşlenmiş kumaş. Yelken ve giysi yapımında kullanılır.", 120, ItemRarity.Uncommon),
                Item.CreateMaterial("Keten", "İşlenmiş keten kumaşı. Kaliteli yelken malzemesi.", 100, ItemRarity.Uncommon),
                Item.CreateMaterial("İşlenmemiş İpek", "Ham ipek lifi. Lüks kumaş yapımında kullanılır.", 80, ItemRarity.Uncommon),
                Item.CreateMaterial("Deri", "İşlenmiş deri. Çeşitli ekipman yapımında kullanılır.", 90, ItemRarity.Uncommon),
                Item.CreateMaterial("Yıpranmış Deri", "Eski ama kullanılabilir deri. Temel işlerde kullanılır.", 60, ItemRarity.Uncommon),

                #endregion

                #region Kaliteli Malzemeler (Nadir)
                Item.CreateMaterial("Güçlendirilmiş Deri", "Özel işlemlerle güçlendirilmiş deri. Dayanıklı ekipman için.", 70, ItemRarity.Rare),
                Item.CreateMaterial("Ham İpek", "Yüksek kalite ipek lifi. Lüks eşya yapımında kullanılır.", 50, ItemRarity.Rare),
                Item.CreateMaterial("İpek", "İşlenmiş ipek kumaşı. En kaliteli tekstil malzemesi.", 40, ItemRarity.Rare),

                #endregion

                #region Paslı Silah Parçaları (Yaygın)
                Item.CreateMaterial("Paslı Kılıç", "Paslı eski kılıç. Demirci işinde kullanılabilir.", 20, ItemRarity.Common),
                Item.CreateMaterial("Paslı Kabza", "Paslı silah kabzası. Silah yapımında kullanılabilir.", 15, ItemRarity.Common),
                Item.CreateMaterial("Paslı Topuz", "Paslı eski topuz. Metal hammaddesi olarak kullanılır.", 25, ItemRarity.Common),

                #endregion

                #region Le per den'in Efsanevi Eşyaları (Efsane)
                Item.CreateQuestItem("Le per den'in Kılıcı", "Efsanevi korsan Le per den'in kılıcı. Büyük güç barındırır."),
                Item.CreateQuestItem("Le per den'in Topçusu", "Le per den'in özel topçu ekipmanı. Ateş gücünü arttırır."),
                Item.CreateMaterial("Le per den'in Çeliği", "Le per den'in özel çeliği. Efsanevi silah yapımında kullanılır.", 10, ItemRarity.Legendary),

                #endregion

                #region Ching Kunte'in Sihirli Eşyaları (Efsane)
                Item.CreateMaterial("Ching Kunte'in Sihirli Tozu", "Gizemli sihirli toz. Büyülü eşya yapımında kullanılır.", 20, ItemRarity.Legendary),
                Item.CreateMaterial("Ching Kunte'nin Keteni", "Sihirli güçlerle dokunmuş keten. Özel yelken yapımında kullanılır.", 15, ItemRarity.Legendary),

                #endregion

                #region Sir Drake Entra'ın Eşyaları (Efsane)
                Item.CreateMaterial("Sir Drake Entra'ın Çeliği", "Asil şövalyenin özel çeliği. Zırh yapımında kullanılır.", 12, ItemRarity.Legendary),
                Item.CreateMaterial("Sir Drake Entra'nın Halatları", "Özel dokunmuş halat. Gemi donanımında kullanılır.", 8, ItemRarity.Legendary),

                #endregion

                #region Symanki'nin Eşyaları (Efsane)
                Item.CreateMaterial("Symanki'nin Gemi Parçası", "Efsanevi gemi parçası. Güçlü gemi yapımında kullanılır.", 5, ItemRarity.Legendary),
                Item.CreateMaterial("Symanki'nin Kemiği", "Efsanevi yaratığın kemiği. Büyülü eşya yapımında kullanılır.", 3, ItemRarity.Legendary),
                Item.CreateMaterial("Symanki'nin Ayısının Derisi", "Efsanevi ayının derisi. En güçlü zırh yapımında kullanılır.", 2, ItemRarity.Legendary),

                #endregion

                #region Barbaros'un Eşyaları (Efsane)
                Item.CreateQuestItem("Barbaros'un Notları", "Barbaros'un kişisel notları. Değerli bilgiler içerir."),
                Item.CreateQuestItem("Barbaros'un Emirleri", "Barbaros'un özel emirleri. Büyük güç ve sorumluluk verir."),

                #endregion

                #region Eksik Malzemeler (Nadir/Efsane)
                Item.CreateMaterial("Çelik", "Yüksek kaliteli metal. Gelişmiş ekipman yapımında kullanılır.", 150, ItemRarity.Rare),
                Item.CreateMaterial("Deriyle Güçlendirilmiş Keten Bez", "Deri ile güçlendirilmiş özel kumaş. Üstün kalite yelken malzemesi.", 30, ItemRarity.Rare),
                Item.CreateMaterial("İpekle Güçlendirilmiş Keten Bez", "İpek ile güçlendirilmiş lüks kumaş. En kaliteli yelken malzemesi.", 20, ItemRarity.Epic),

                #endregion

                #region Balıklar (Yaygın)
                Item.CreateMaterial("Zargana", "Uzun ve ince balık. Lezzetli ve besleyici.", 200, ItemRarity.Common),
                Item.CreateMaterial("Hamsi", "Küçük gümüş balığı. Yaygın ve lezzetli.", 300, ItemRarity.Common),
                Item.CreateMaterial("Levrek", "Kaliteli deniz balığı. Yüksek besleyicilik.", 150, ItemRarity.Common),
                Item.CreateMaterial("Çupra", "Büyük deniz balığı. Değerli protein kaynağı.", 120, ItemRarity.Common),
                Item.CreateMaterial("İstavrit", "Hızlı yüzen balık. Taze ve lezzetli.", 180, ItemRarity.Common),
                Item.CreateMaterial("Palamut", "Güçlü deniz balığı. Yüksek kaliteli et.", 100, ItemRarity.Common),
                Item.CreateMaterial("Uskumru", "Yağlı deniz balığı. Besleyici ve lezzetli.", 140, ItemRarity.Common),
                Item.CreateMaterial("Sardalya", "Küçük gümüş balığı. Çok yaygın.", 250, ItemRarity.Common),
                Item.CreateMaterial("Kalkan", "Büyük yassı balık. Değerli et.", 80, ItemRarity.Uncommon),
                Item.CreateMaterial("Dil Balığı", "Yassı deniz balığı. Narin lezzet.", 70, ItemRarity.Uncommon),
                Item.CreateMaterial("Mezgit", "Orta boy deniz balığı. Kaliteli protein.", 110, ItemRarity.Common),
                Item.CreateMaterial("Barbunya", "Kırmızı deniz balığı. Lezzetli ve değerli.", 90, ItemRarity.Uncommon),
                Item.CreateMaterial("Kılıç Balığı", "Büyük avcı balığı. Çok değerli.", 40, ItemRarity.Rare),
                Item.CreateMaterial("Köpek Balığı", "Güçlü avcı balığı. Efsanevi boy.", 20, ItemRarity.Epic),
                Item.CreateMaterial("Yunus Balığı", "Zeki deniz memeli. Çok nadir.", 5, ItemRarity.Legendary),
                Item.CreateMaterial("Lüfer", "Avcı deniz balığı. Lezzetli et.", 85, ItemRarity.Uncommon),
                Item.CreateMaterial("Çinekop", "Küçük deniz balığı. Yaygın tür.", 160, ItemRarity.Common),
                Item.CreateMaterial("Gümüş Balığı", "Parlak gümüş renkli balık. Güzel görünüm.", 50, ItemRarity.Rare),
                Item.CreateMaterial("Altın Balığı", "Nadide altın renkli balık. Çok değerli.", 25, ItemRarity.Epic),
                Item.CreateMaterial("Ton Balığı", "Büyük okyanusal balık. Mükemmel et.", 30, ItemRarity.Rare),
                Item.CreateMaterial("Morina", "Soğuk deniz balığı. Kaliteli protein.", 60, ItemRarity.Uncommon),
                Item.CreateMaterial("Orkinos", "Dev okyanusal balık. Efsanevi boyut.", 15, ItemRarity.Legendary),
                Item.CreateMaterial("Karides", "Deniz kabuklusu. Lezzetli ve değerli.", 80, ItemRarity.Uncommon),
                Item.CreateMaterial("Mürekkep Balığı", "Gizemli deniz canlısı. Özel mürekkep.", 45, ItemRarity.Rare),
                Item.CreateMaterial("Deniz Anası", "Şeffaf deniz canlısı. Nadir bulunur.", 35, ItemRarity.Rare),

                #endregion

                #region Yelkenler (Ekipman)
                Item.CreateEquipment("Paçavra Yelken", "En basit yelken türü. Acemi denizciler için.", EquipmentSlotType.Sail, 1, ItemRarity.Common, 50),
                Item.CreateEquipment("Yamalı Yelken", "Yamalarla güçlendirilmiş yelken. Orta kalite.", EquipmentSlotType.Sail, 5, ItemRarity.Common, 80),
                Item.CreateEquipment("Keten Yelken", "Kaliteli keten kumaşından yapılmış yelken.", EquipmentSlotType.Sail, 10, ItemRarity.Uncommon, 120),
                Item.CreateEquipment("Bahriyeli Yelken", "Profesyonel denizciler için üstün kalite yelken.", EquipmentSlotType.Sail, 20, ItemRarity.Rare, 200),
                Item.CreateEquipment("Rüzgâr Yutan", "Efsanevi yelken. Rüzgarı büyülü güçle emdiriyor.", EquipmentSlotType.Sail, 40, ItemRarity.Epic, 350),
                Item.CreateEquipment("Ejder Kanadı", "Ejder kanadından ilhamlı efsanevi yelken. Maksimum hız.", EquipmentSlotType.Sail, 60, ItemRarity.Legendary, 500),

                #endregion

                #region Güverteler (Ekipman)
                Item.CreateEquipment("Acemi Güverte", "Basit tahta güverte. Yeni başlayanlar için.", EquipmentSlotType.Deck, 1, ItemRarity.Common, 60),
                Item.CreateEquipment("Denizci Güverte", "Güçlendirilmiş tahta güverte. Orta seviye.", EquipmentSlotType.Deck, 5, ItemRarity.Common, 100),
                Item.CreateEquipment("Korsan Güverte", "Korsan tarzı güçlü güverte. Savaş için optimize.", EquipmentSlotType.Deck, 15, ItemRarity.Uncommon, 180),
                Item.CreateEquipment("Kaptan Güverte", "Kaptan seviyesi lüks güverte. Üstün kalite.", EquipmentSlotType.Deck, 25, ItemRarity.Rare, 280),
                Item.CreateEquipment("Efsanevi Güverte", "Efsanevi malzemelerle yapılmış güverte.", EquipmentSlotType.Deck, 45, ItemRarity.Epic, 450),
                Item.CreateEquipment("Barbaros Güverte", "Barbaros'un kişisel tasarımı. Mükemmel güverte.", EquipmentSlotType.Deck, 65, ItemRarity.Legendary, 700),

                #endregion
            };

            // Code ve fiyat ayarlarını yap
            UpdateItemCodes(items);
            UpdateItemPrices(items);

            // Tüm itemları veritabanına ekle
            await context.Items.AddRangeAsync(items);
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Item code'larını otomatik olarak günceller
        /// </summary>
        private static void UpdateItemCodes(List<Item> items)
        {
            int materialCode = 410001; // MATERIALS kategorisi base code'u
            int questCode = 990001;    // QUEST_ITEMS kategorisi base code'u
            int sailCode = 372001;     // SAIL_PARTS kategorisi base code'u  
            int deckCode = 370001;     // DECK_PARTS kategorisi base code'u
            int equipmentCode = 250001; // ARMOR kategorisi base code'u (genel ekipman)

            foreach (var item in items)
            {
                // Item tipine göre code ata
                switch (item.Type)
                {
                    case ItemType.Material:
                        item.UpdateCode(materialCode++);
                        break;
                    case ItemType.QuestItem:
                        item.UpdateCode(questCode++);
                        break;
                    case ItemType.Equipment:
                        // Equipment slot tipine göre uygun kod ata
                        switch (item.EquipmentSlot)
                        {
                            case EquipmentSlotType.Sail:
                                item.UpdateCode(sailCode++);
                                break;
                            case EquipmentSlotType.Deck:
                                item.UpdateCode(deckCode++);
                                break;
                            default:
                                item.UpdateCode(equipmentCode++);
                                break;
                        }
                        break;
                    default:
                        item.UpdateCode(999999); // Varsayılan kod
                        break;
                }
            }
        }

        /// <summary>
        /// Fiyatları nadirlik seviyesine göre otomatik ayarlar
        /// </summary>
        private static void UpdateItemPrices(List<Item> items)
        {
            foreach (var item in items)
            {
                if (item.Type == ItemType.QuestItem)
                {
                    // Quest itemların fiyatı yok
                    item.UpdatePrices(0, 0);
                    continue;
                }

                // Nadirlik seviyesine göre fiyat hesapla
                var random = new Random();
                int basePrice;
                switch (item.Rarity)
                {
                    case ItemRarity.Common:
                        basePrice = random.Next(5, 15);
                        break;
                    case ItemRarity.Uncommon:
                        basePrice = random.Next(15, 35);
                        break;
                    case ItemRarity.Rare:
                        basePrice = random.Next(35, 75);
                        break;
                    case ItemRarity.Epic:
                        basePrice = random.Next(75, 150);
                        break;
                    case ItemRarity.Legendary:
                        basePrice = random.Next(150, 300);
                        break;
                    default:
                        basePrice = 10;
                        break;
                }

                // Satış fiyatı = base price
                // Satın alma fiyatı = satış fiyatının %60'ı
                var sellPrice = basePrice;
                var buyPrice = (int)(sellPrice * 0.6);

                item.UpdatePrices(sellPrice, buyPrice);
            }
        }

        /// <summary>
        /// Duplicate kod problemini çözmek için mevcut itemları temizler
        /// </summary>
        private static async Task CleanupDuplicateItemsAsync(GameDbContext context)
        {
            try
            {
                // Tüm mevcut itemları sil
                var existingItems = await context.Items.ToListAsync();
                if (existingItems.Any())
                {
                    context.Items.RemoveRange(existingItems);
                    await context.SaveChangesAsync();
                }
            }
            catch (Exception)
            {
                // Cleanup hatası varsa görmezden gel, normal seeding devam etsin
            }
        }
    }
} 