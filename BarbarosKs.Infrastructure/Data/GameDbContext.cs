using Microsoft.EntityFrameworkCore;
using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Infrastructure.Data
{
    public class GameDbContext : DbContext
    {
        public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }

        // --- Veritabanı Tablolarımızı Temsil Eden DbSet'ler ---
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Player> Players { get; set; }
        public DbSet<Ship> Ships { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<InventoryItem> InventoryItems { get; set; }
        public DbSet<EquipmentSlot> EquipmentSlots { get; set; }
        public DbSet<Recipe> Recipes { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<AccountLoginHistory> AccountLoginHistories { get; set; }
        public DbSet<PlayerFriend> PlayerFriends { get; set; }
        public DbSet<ShipLog> ShipLogs { get; set; }
        public DbSet<Achievement> Achievements { get; set; }
        public DbSet<PlayerAchievement> PlayerAchievements { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===================================================================
            // === INDEX TANIMLAMALARI (PERFORMANS İÇİN) ===
            // ===================================================================

            // --- Account Tablosu Index'leri ---
            modelBuilder.Entity<Account>(entity =>
            {
                // Email ile çok sık arama yapılacak (Login işlemi). Bu index, bu işlemi hızlandırır.
                // IsUnique=true, aynı email ile ikinci bir kayıt olmasını veritabanı seviyesinde engeller.
                entity.HasIndex(a => a.Email).IsUnique();
            });

            // --- Player Tablosu Index'leri ---
            modelBuilder.Entity<Player>(entity =>
            {
                // Username ile sıkça arama yapılacak (Arkadaş ekleme, profil görüntüleme vb.).
                entity.HasIndex(p => p.Username).IsUnique();
                
                // AccountId, Account ve Player tablolarını birleştiren sorgular için kritiktir.
                // EF Core bunu ForeignKey için genelde otomatik yapar, ama açıkça belirtmek en iyisidir.
                entity.HasIndex(p => p.AccountId);
            });

            // --- Ship Tablosu Index'leri ---
            modelBuilder.Entity<Ship>(entity =>
            {
                // Bir oyuncuya ait tüm gemileri hızlıca listelemek için bu index zorunludur.
                entity.HasIndex(s => s.PlayerId);
            });
            
            // --- Item Tablosu Index'leri ---
            modelBuilder.Entity<Item>(entity =>
            {
                // Eşyaları tipine göre aramak (örn: "tüm gülleleri getir") çok yaygın bir işlemdir.
                entity.HasIndex(i => i.Type);
            });

            // --- InventoryItem Tablosu Index'leri ---
            modelBuilder.Entity<InventoryItem>(entity =>
            {
                // Bir geminin ambarındaki tüm eşyaları listelemek için en önemli sorgu.
                entity.HasIndex(i => i.ShipId);

                // Bir geminin belirli bir eşyaya sahip olup olmadığını ve miktarını
                // çok hızlı kontrol etmek için birleşik (composite) index.
                entity.HasIndex(i => new { i.ShipId, i.ItemId }).IsUnique();
            });


            // ===================================================================
            // === İLİŞKİ TANIMLAMALARI (RELATIONSHIPS) ===
            // ===================================================================
            
            // Account -> Player (Bire Bir İlişki)
            modelBuilder.Entity<Account>()
                .HasOne(a => a.Player)
                .WithOne(p => p.Account)
                .HasForeignKey<Player>(p => p.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            // Player -> Ships (Bire Çok İlişki)
            modelBuilder.Entity<Player>()
                .HasMany(p => p.Ships)
                .WithOne(s => s.Player)
                .HasForeignKey(s => s.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Player -> ActiveShip (Bire Bir İlişki - Özel Durum)
            modelBuilder.Entity<Player>()
                .HasOne(p => p.ActiveShip)
                .WithOne()
                .HasForeignKey<Player>(p => p.ActiveShipId)
                .OnDelete(DeleteBehavior.SetNull);

            // Ship -> Hold (InventoryItems) (Bire Çok İlişki)
            modelBuilder.Entity<Ship>()
                .HasMany(s => s.Hold)
                .WithOne(i => i.Ship)
                .HasForeignKey(i => i.ShipId)
                .OnDelete(DeleteBehavior.Cascade);

            // ... Diğer tüm ilişki tanımlamalarınız ...
        }
    }
}