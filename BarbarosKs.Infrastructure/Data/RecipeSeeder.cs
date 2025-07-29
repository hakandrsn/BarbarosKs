using BarbarosKs.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Data
{
    /// <summary>
    /// Oyun başlangıcında tüm tarifleri veritabanına ekler
    /// </summary>
    public static class RecipeSeeder
    {
        /// <summary>
        /// Tüm tarifleri veritabanına ekler
        /// </summary>
        public static async Task SeedRecipesAsync(GameDbContext context)
        {
            // Eğer recipe tablosunda veri varsa seeding yapma
            if (await context.Recipes.AnyAsync())
            {
                return;
            }

            // Önce tüm item'ları memory'e alalım (ID'leri bulmak için)
            var allItems = await context.Items.ToListAsync();

            // Helper method - item adına göre ID bulur
            int GetItemId(string itemName)
            {
                var item = allItems.FirstOrDefault(i => i.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase));
                return item?.Code ?? 0;
            }

            var recipes = new List<Recipe>();

            #region Temel Malzeme Tarifleri
            
            // 10 odun -> 1 kereste
            var keresteTarifi = Recipe.CreateBasicRecipe(GetItemId("Kereste"), 1, "Kereste Üretimi");
            recipes.Add(keresteTarifi);

            // 12 kereste -> 1 kontraplak
            var kontraplakTarifi = Recipe.CreateBasicRecipe(GetItemId("Kontraplak"), 1, "Kontraplak Üretimi");
            recipes.Add(kontraplakTarifi);

            // 5 demir + 3 kömür -> 1 çelik
            var celikTarifi = Recipe.CreateBasicRecipe(GetItemId("Çelik"), 1, "Çelik Üretimi");
            recipes.Add(celikTarifi);

            // 8 odun -> 1 odun reçinesi
            var odunRecinesiTarifi = Recipe.CreateBasicRecipe(GetItemId("Odun Reçinesi"), 1, "Odun Reçinesi Üretimi");
            recipes.Add(odunRecinesiTarifi);

            // 9 balık yağı -> 1 işlenmiş yağ
            var islenmisYagTarifi = Recipe.CreateBasicRecipe(GetItemId("İşlenmiş Yağ"), 1, "İşlenmiş Yağ Üretimi");
            recipes.Add(islenmisYagTarifi);

            // 2 işlenmiş yağ + 1 odun reçinesi -> güverte cilası
            var guverteCilasiTarifi = Recipe.CreateBasicRecipe(GetItemId("Güverte Cilası"), 1, "Güverte Cilası Üretimi");
            recipes.Add(guverteCilasiTarifi);

            // 12 bez -> 1 basit kumaş
            var basitKumasTarifi = Recipe.CreateBasicRecipe(GetItemId("Basit Kumaş"), 1, "Basit Kumaş Üretimi");
            recipes.Add(basitKumasTarifi);

            // 8 basit kumaş + 2 ham keten -> 1 keten
            var ketenTarifi = Recipe.CreateBasicRecipe(GetItemId("Keten"), 1, "Keten Üretimi");
            recipes.Add(ketenTarifi);

            // 18 basit kumaş + 2 işlenmemiş ipek -> 1 ipek
            var ipekTarifi = Recipe.CreateBasicRecipe(GetItemId("İpek"), 1, "İpek Üretimi");
            recipes.Add(ipekTarifi);

            // 6 ham deri -> 1 deri
            var deriTarifi = Recipe.CreateBasicRecipe(GetItemId("Deri"), 1, "Deri Üretimi");
            recipes.Add(deriTarifi);

            // 4 yıpranmış deri -> 1 deri
            var deriTarifi2 = Recipe.CreateBasicRecipe(GetItemId("Deri"), 1, "Deri Üretimi (Yıpranmış)");
            recipes.Add(deriTarifi2);

            // 4 deri -> 1 güçlendirilmiş deri
            var guclendirimisDeriTarifi = Recipe.CreateBasicRecipe(GetItemId("Güçlendirilmiş Deri"), 1, "Güçlendirilmiş Deri Üretimi");
            recipes.Add(guclendirimisDeriTarifi);

            // 24 ham ipek -> 1 ipek
            var ipekTarifi2 = Recipe.CreateBasicRecipe(GetItemId("İpek"), 1, "İpek Üretimi (Ham)");
            recipes.Add(ipekTarifi2);

            // 6 deri + 2 keten -> deriyle güçlendirilmiş keten bez
            var deriyleGuclendirilmisTarifi = Recipe.CreateBasicRecipe(GetItemId("Deriyle Güçlendirilmiş Keten Bez"), 1, "Deriyle Güçlendirilmiş Keten Bez Üretimi");
            recipes.Add(deriyleGuclendirilmisTarifi);

            // 4 ipek + 2 keten -> ipekle güçlendirilmiş keten bez
            var ipekleGuclendirilmisTarifi = Recipe.CreateBasicRecipe(GetItemId("İpekle Güçlendirilmiş Keten Bez"), 1, "İpekle Güçlendirilmiş Keten Bez Üretimi");
            recipes.Add(ipekleGuclendirilmisTarifi);

            #endregion

            #region Yelken Tarifleri

            // 8 basit kumaş -> Paçavra Yelken
            var pacavraYelkenTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Paçavra Yelken"), 1, "Paçavra Yelken Üretimi", 1, 300);
            recipes.Add(pacavraYelkenTarifi);

            // 26 basit kumaş + 2 keten -> Yamalı yelken
            var yamaliYelkenTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Yamalı Yelken"), 1, "Yamalı Yelken Üretimi", 5, 600);
            recipes.Add(yamaliYelkenTarifi);

            // 40 basit kumaş + 20 keten + 1 ching kunte'nin keteni -> Keten yelken
            var ketenYelkenTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Keten Yelken"), 1, "Keten Yelken Üretimi", 10, 1200);
            recipes.Add(ketenYelkenTarifi);

            // 60 basit kumaş + 10 keten + 6 ipek + 1 deri + 12 sir drake entra'nın halatları -> Bahriyeli yelken
            var bahriyeYelkenTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Bahriyeli Yelken"), 1, "Bahriyeli Yelken Üretimi", 20, 2400);
            recipes.Add(bahriyeYelkenTarifi);

            // 8 deriyle güçlendirilmiş keten bez + 120 deri + 700 keten + 8 symanki'nin ayısının derisi -> Rüzgâr yutan
            var ruzgarYutanTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Rüzgâr Yutan"), 1, "Rüzgâr Yutan Üretimi", 40, 4800);
            recipes.Add(ruzgarYutanTarifi);

            // 1 barbarosun emirleri + 600 ipek + 220 ipekle güçlendirilmiş keten bez + 2000 keten -> Ejder kanadı
            var ejderKanadiTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Ejder Kanadı"), 1, "Ejder Kanadı Üretimi", 60, 7200);
            recipes.Add(ejderKanadiTarifi);

            #endregion

            #region Güverte Tarifleri

            // 5 kereste + 1 demir -> Acemi Güverte
            var acemiGuverteTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Acemi Güverte"), 1, "Acemi Güverte Üretimi", 1, 400);
            recipes.Add(acemiGuverteTarifi);

            // 12 kereste + 8 demir + 1 le per den'in çeliği -> Denizci Güverte
            var denizciGuverteTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Denizci Güverte"), 1, "Denizci Güverte Üretimi", 5, 800);
            recipes.Add(denizciGuverteTarifi);

            // 90 kereste + 5 çelik + 1 ching kunte'nin sihirli tozu -> Korsan Güverte
            var korsanGuverteTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Korsan Güverte"), 1, "Korsan Güverte Üretimi", 15, 1600);
            recipes.Add(korsanGuverteTarifi);

            // 24 Kontraplak + 12 çelik + 5 sir drake entra'ın çeliği -> Kaptan Güverte
            var kaptanGuverteTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Kaptan Güverte"), 1, "Kaptan Güverte Üretimi", 25, 3200);
            recipes.Add(kaptanGuverteTarifi);

            // 96 kontraplak + 43 çelik + 8 güverte cilası + 2 symanki'nin gemi parçası -> Efsanevi Güverte
            var efsaneviGuverteTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Efsanevi Güverte"), 1, "Efsanevi Güverte Üretimi", 45, 6400);
            recipes.Add(efsaneviGuverteTarifi);

            // 700 kontraplak + 150 çelik + 36 güverte cilası + 2 Barbaros'un notları + 1 Symanski'nin kemiği -> Barbaros Güverte
            var barbarosGuverteTarifi = Recipe.CreateAdvancedRecipe(GetItemId("Barbaros Güverte"), 1, "Barbaros Güverte Üretimi", 65, 9600);
            recipes.Add(barbarosGuverteTarifi);

            #endregion

            // Veritabanına ekle
            await context.Recipes.AddRangeAsync(recipes);
            await context.SaveChangesAsync();

            // Şimdi malzemeleri ekleyelim (recipe ID'ler artık set edildi)
            await AddRecipeIngredientsAsync(context, recipes, GetItemId);
        }

        /// <summary>
        /// Recipe malzemelerini ekler
        /// </summary>
        private static async Task AddRecipeIngredientsAsync(GameDbContext context, List<Recipe> recipes, Func<string, int> getItemId)
        {
            var ingredients = new List<RecipeIngredient>();

            // Helper method - recipe adına göre recipe bulur
            Recipe GetRecipe(string recipeName)
            {
                return recipes.First(r => r.Name.Contains(recipeName));
            }

            #region Temel Malzeme Malzemeleri

            // Kereste: 10 odun -> 1 kereste
            var kereste = GetRecipe("Kereste Üretimi");
            ingredients.Add(new RecipeIngredient(kereste.Id, getItemId("Odun"), 10));

            // Kontraplak: 12 kereste -> 1 kontraplak
            var kontraplak = GetRecipe("Kontraplak Üretimi");
            ingredients.Add(new RecipeIngredient(kontraplak.Id, getItemId("Kereste"), 12));

            // Çelik: 5 demir + 3 kömür -> 1 çelik
            var celik = GetRecipe("Çelik Üretimi");
            ingredients.Add(new RecipeIngredient(celik.Id, getItemId("Demir"), 5));
            ingredients.Add(new RecipeIngredient(celik.Id, getItemId("Kömür"), 3));

            // Odun Reçinesi: 8 odun -> 1 odun reçinesi
            var odunRecinesi = GetRecipe("Odun Reçinesi Üretimi");
            ingredients.Add(new RecipeIngredient(odunRecinesi.Id, getItemId("Odun"), 8));

            // İşlenmiş Yağ: 9 balık yağı -> 1 işlenmiş yağ
            var islenmisYag = GetRecipe("İşlenmiş Yağ Üretimi");
            ingredients.Add(new RecipeIngredient(islenmisYag.Id, getItemId("Balık Yağı"), 9));

            // Güverte Cilası: 2 işlenmiş yağ + 1 odun reçinesi -> güverte cilası
            var guverteCilasi = GetRecipe("Güverte Cilası Üretimi");
            ingredients.Add(new RecipeIngredient(guverteCilasi.Id, getItemId("İşlenmiş Yağ"), 2));
            ingredients.Add(new RecipeIngredient(guverteCilasi.Id, getItemId("Odun Reçinesi"), 1));

            // Basit Kumaş: 12 bez -> 1 basit kumaş
            var basitKumas = GetRecipe("Basit Kumaş Üretimi");
            ingredients.Add(new RecipeIngredient(basitKumas.Id, getItemId("Bez"), 12));

            // Keten: 8 basit kumaş + 2 ham keten -> 1 keten
            var keten = GetRecipe("Keten Üretimi");
            ingredients.Add(new RecipeIngredient(keten.Id, getItemId("Basit Kumaş"), 8));
            ingredients.Add(new RecipeIngredient(keten.Id, getItemId("Ham Keten"), 2));

            // İpek: 18 basit kumaş + 2 işlenmemiş ipek -> 1 ipek
            var ipek = GetRecipe("İpek Üretimi");
            ingredients.Add(new RecipeIngredient(ipek.Id, getItemId("Basit Kumaş"), 18));
            ingredients.Add(new RecipeIngredient(ipek.Id, getItemId("İşlenmemiş İpek"), 2));

            // Deri: 6 ham deri -> 1 deri
            var deri = GetRecipe("Deri Üretimi");
            ingredients.Add(new RecipeIngredient(deri.Id, getItemId("Ham Deri"), 6));

            // Deri (Yıpranmış): 4 yıpranmış deri -> 1 deri
            var deri2 = GetRecipe("Deri Üretimi (Yıpranmış)");
            ingredients.Add(new RecipeIngredient(deri2.Id, getItemId("Yıpranmış Deri"), 4));

            // Güçlendirilmiş Deri: 4 deri -> 1 güçlendirilmiş deri
            var guclendirilmisDeri = GetRecipe("Güçlendirilmiş Deri Üretimi");
            ingredients.Add(new RecipeIngredient(guclendirilmisDeri.Id, getItemId("Deri"), 4));

            // İpek (Ham): 24 ham ipek -> 1 ipek
            var ipek2 = GetRecipe("İpek Üretimi (Ham)");
            ingredients.Add(new RecipeIngredient(ipek2.Id, getItemId("Ham İpek"), 24));

            // Deriyle Güçlendirilmiş Keten Bez: 6 deri + 2 keten -> deriyle güçlendirilmiş keten bez
            var deriyleGuclendirilmis = GetRecipe("Deriyle Güçlendirilmiş Keten Bez Üretimi");
            ingredients.Add(new RecipeIngredient(deriyleGuclendirilmis.Id, getItemId("Deri"), 6));
            ingredients.Add(new RecipeIngredient(deriyleGuclendirilmis.Id, getItemId("Keten"), 2));

            // İpekle Güçlendirilmiş Keten Bez: 4 ipek + 2 keten -> ipekle güçlendirilmiş keten bez
            var ipekleGuclendirilmis = GetRecipe("İpekle Güçlendirilmiş Keten Bez Üretimi");
            ingredients.Add(new RecipeIngredient(ipekleGuclendirilmis.Id, getItemId("İpek"), 4));
            ingredients.Add(new RecipeIngredient(ipekleGuclendirilmis.Id, getItemId("Keten"), 2));

            #endregion

            #region Yelken Malzemeleri

            // Paçavra Yelken: 8 basit kumaş
            var pacavraYelken = GetRecipe("Paçavra Yelken Üretimi");
            ingredients.Add(new RecipeIngredient(pacavraYelken.Id, getItemId("Basit Kumaş"), 8));

            // Yamalı Yelken: 26 basit kumaş + 2 keten
            var yamaliYelken = GetRecipe("Yamalı Yelken Üretimi");
            ingredients.Add(new RecipeIngredient(yamaliYelken.Id, getItemId("Basit Kumaş"), 26));
            ingredients.Add(new RecipeIngredient(yamaliYelken.Id, getItemId("Keten"), 2));

            // Keten Yelken: 40 basit kumaş + 20 keten + 1 ching kunte'nin keteni
            var ketenYelken = GetRecipe("Keten Yelken Üretimi");
            ingredients.Add(new RecipeIngredient(ketenYelken.Id, getItemId("Basit Kumaş"), 40));
            ingredients.Add(new RecipeIngredient(ketenYelken.Id, getItemId("Keten"), 20));
            ingredients.Add(new RecipeIngredient(ketenYelken.Id, getItemId("Ching Kunte'nin Keteni"), 1));

            // Bahriyeli Yelken: 60 basit kumaş + 10 keten + 6 ipek + 1 deri + 12 sir drake entra'nın halatları
            var bahriyeYelken = GetRecipe("Bahriyeli Yelken Üretimi");
            ingredients.Add(new RecipeIngredient(bahriyeYelken.Id, getItemId("Basit Kumaş"), 60));
            ingredients.Add(new RecipeIngredient(bahriyeYelken.Id, getItemId("Keten"), 10));
            ingredients.Add(new RecipeIngredient(bahriyeYelken.Id, getItemId("İpek"), 6));
            ingredients.Add(new RecipeIngredient(bahriyeYelken.Id, getItemId("Deri"), 1));
            ingredients.Add(new RecipeIngredient(bahriyeYelken.Id, getItemId("Sir Drake Entra'nın Halatları"), 12));

            // Rüzgâr Yutan: 8 deriyle güçlendirilmiş keten bez + 120 deri + 700 keten + 8 symanki'nin ayısının derisi
            var ruzgarYutan = GetRecipe("Rüzgâr Yutan Üretimi");
            ingredients.Add(new RecipeIngredient(ruzgarYutan.Id, getItemId("Deriyle Güçlendirilmiş Keten Bez"), 8));
            ingredients.Add(new RecipeIngredient(ruzgarYutan.Id, getItemId("Deri"), 120));
            ingredients.Add(new RecipeIngredient(ruzgarYutan.Id, getItemId("Keten"), 700));
            ingredients.Add(new RecipeIngredient(ruzgarYutan.Id, getItemId("Symanki'nin Ayısının Derisi"), 8));

            // Ejder Kanadı: 1 barbarosun emirleri + 600 ipek + 220 ipekle güçlendirilmiş keten bez + 2000 keten
            var ejderKanadi = GetRecipe("Ejder Kanadı Üretimi");
            ingredients.Add(new RecipeIngredient(ejderKanadi.Id, getItemId("Barbaros'un Emirleri"), 1));
            ingredients.Add(new RecipeIngredient(ejderKanadi.Id, getItemId("İpek"), 600));
            ingredients.Add(new RecipeIngredient(ejderKanadi.Id, getItemId("İpekle Güçlendirilmiş Keten Bez"), 220));
            ingredients.Add(new RecipeIngredient(ejderKanadi.Id, getItemId("Keten"), 2000));

            #endregion

            #region Güverte Malzemeleri

            // Acemi Güverte: 5 kereste + 1 demir
            var acemiGuverte = GetRecipe("Acemi Güverte Üretimi");
            ingredients.Add(new RecipeIngredient(acemiGuverte.Id, getItemId("Kereste"), 5));
            ingredients.Add(new RecipeIngredient(acemiGuverte.Id, getItemId("Demir"), 1));

            // Denizci Güverte: 12 kereste + 8 demir + 1 le per den'in çeliği
            var denizciGuverte = GetRecipe("Denizci Güverte Üretimi");
            ingredients.Add(new RecipeIngredient(denizciGuverte.Id, getItemId("Kereste"), 12));
            ingredients.Add(new RecipeIngredient(denizciGuverte.Id, getItemId("Demir"), 8));
            ingredients.Add(new RecipeIngredient(denizciGuverte.Id, getItemId("Le per den'in Çeliği"), 1));

            // Korsan Güverte: 90 kereste + 5 çelik + 1 ching kunte'nin sihirli tozu
            var korsanGuverte = GetRecipe("Korsan Güverte Üretimi");
            ingredients.Add(new RecipeIngredient(korsanGuverte.Id, getItemId("Kereste"), 90));
            ingredients.Add(new RecipeIngredient(korsanGuverte.Id, getItemId("Çelik"), 5));
            ingredients.Add(new RecipeIngredient(korsanGuverte.Id, getItemId("Ching Kunte'in Sihirli Tozu"), 1));

            // Kaptan Güverte: 24 Kontraplak + 12 çelik + 5 sir drake entra'ın çeliği
            var kaptanGuverte = GetRecipe("Kaptan Güverte Üretimi");
            ingredients.Add(new RecipeIngredient(kaptanGuverte.Id, getItemId("Kontraplak"), 24));
            ingredients.Add(new RecipeIngredient(kaptanGuverte.Id, getItemId("Çelik"), 12));
            ingredients.Add(new RecipeIngredient(kaptanGuverte.Id, getItemId("Sir Drake Entra'ın Çeliği"), 5));

            // Efsanevi Güverte: 96 kontraplak + 43 çelik + 8 güverte cilası + 2 symanki'nin gemi parçası
            var efsaneviGuverte = GetRecipe("Efsanevi Güverte Üretimi");
            ingredients.Add(new RecipeIngredient(efsaneviGuverte.Id, getItemId("Kontraplak"), 96));
            ingredients.Add(new RecipeIngredient(efsaneviGuverte.Id, getItemId("Çelik"), 43));
            ingredients.Add(new RecipeIngredient(efsaneviGuverte.Id, getItemId("Güverte Cilası"), 8));
            ingredients.Add(new RecipeIngredient(efsaneviGuverte.Id, getItemId("Symanki'nin Gemi Parçası"), 2));

            // Barbaros Güverte: 700 kontraplak + 150 çelik + 36 güverte cilası + 2 Barbaros'un notları + 1 Symanski'nin kemiği
            var barbarosGuverte = GetRecipe("Barbaros Güverte Üretimi");
            ingredients.Add(new RecipeIngredient(barbarosGuverte.Id, getItemId("Kontraplak"), 700));
            ingredients.Add(new RecipeIngredient(barbarosGuverte.Id, getItemId("Çelik"), 150));
            ingredients.Add(new RecipeIngredient(barbarosGuverte.Id, getItemId("Güverte Cilası"), 36));
            ingredients.Add(new RecipeIngredient(barbarosGuverte.Id, getItemId("Barbaros'un Notları"), 2));
            ingredients.Add(new RecipeIngredient(barbarosGuverte.Id, getItemId("Symanki'nin Kemiği"), 1));

            #endregion

            // Malzemeleri veritabanına ekle
            await context.RecipeIngredients.AddRangeAsync(ingredients);
            await context.SaveChangesAsync();
        }
    }
} 