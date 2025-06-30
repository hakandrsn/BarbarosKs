using Microsoft.EntityFrameworkCore;
using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Infrastructure.Data
{
    public class GameDbContext : DbContext
    {
        public GameDbContext(DbContextOptions<GameDbContext> options) : base(options)
        {
        }

        // --- Veritabanı Tablolarımızı Temsil Eden DbSet'ler ---
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Player> Players { get; set; }
        public DbSet<Ship> Ships { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<InventoryItem> InventoryItems { get; set; }
        public DbSet<EquipmentSlot> EquipmentSlots { get; set; }
        public DbSet<Recipe> Recipes { get; set; }
        public DbSet<RecipeIngredient> RecipeIngredients { get; set; } // Eklendi
        public DbSet<Role> Roles { get; set; }
        public DbSet<AccountLoginHistory> AccountLoginHistories { get; set; }
        public DbSet<PlayerFriend> PlayerFriends { get; set; }
        public DbSet<PlayerMessage> PlayerMessages { get; set; } // Eklendi
        public DbSet<ShipLog> ShipLogs { get; set; }
        public DbSet<Achievement> Achievements { get; set; }
        public DbSet<PlayerAchievement> PlayerAchievements { get; set; }

        /// <summary>
        /// Bu metot, veritabanı modeli oluşturulurken EF Core tarafından çağrılır.
        /// Burada sadece Data Annotations ile yapılamayan karmaşık ayarları, index'leri ve ilişkileri tanımlıyoruz.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===================================================================
            // === BENZERSİZ KISITLAMALAR VE INDEX'LER (PERFORMANS İÇİN) ===
            // ===================================================================

            modelBuilder.Entity<Account>(e => e.HasIndex(a => a.Email).IsUnique());
            modelBuilder.Entity<Player>(e => e.HasIndex(p => p.Username).IsUnique());
            modelBuilder.Entity<Ship>(e => e.HasIndex(s => s.PlayerId));
            modelBuilder.Entity<Ship>(e => e.HasIndex(s => s.Name).IsUnique());
            
            modelBuilder.Entity<Item>(e => e.HasIndex(i => i.Code).IsUnique());
            modelBuilder.Entity<Item>(e => e.HasIndex(i => i.Name).IsUnique());
            
            modelBuilder.Entity<InventoryItem>(e => e.HasIndex(i => new { i.ShipId, i.ItemId }).IsUnique());

            // ===================================================================
            // === İLİŞKİ TANIMLAMALARI (RELATIONSHIPS) ===
            // ===================================================================

            // Account <=> Player (Bire Bir)
            modelBuilder.Entity<Account>()
                .HasOne(a => a.Player)
                .WithOne(p => p.Account)
                .HasForeignKey<Player>(p => p.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            // Player <=> Ship (Bire Çok)
            modelBuilder.Entity<Player>()
                .HasMany(p => p.Ships)
                .WithOne(s => s.Player)
                .HasForeignKey(s => s.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            // Player -> ActiveShip (Özel Bire Bir İlişki)
            modelBuilder.Entity<Player>()
                .HasOne(p => p.ActiveShip)
                .WithOne()
                .HasForeignKey<Player>(p => p.ActiveShipId)
                .IsRequired(false) // <-- YENİ EKLENEN SATIR: Bu alanın boş olabileceğini belirtiyoruz.
                .OnDelete(DeleteBehavior.SetNull);

            // Ship <=> Hold/Inventory (Bire Çok)
            modelBuilder.Entity<Ship>()
                .HasMany(s => s.Hold)
                .WithOne(i => i.Ship)
                .HasForeignKey(i => i.ShipId)
                .OnDelete(DeleteBehavior.Cascade);

            // Player <=> Friends (Çoka Çok - Ara Tablo ile)
            modelBuilder.Entity<PlayerFriend>(e =>
            {
                e.HasKey(pf => new { pf.PlayerId, pf.FriendId });

                e.HasOne(pf => pf.Player)
                    .WithMany(p => p.Friends)
                    .HasForeignKey(pf => pf.PlayerId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(pf => pf.Friend)
                    .WithMany()
                    .HasForeignKey(pf => pf.FriendId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<PlayerMessage>(e =>
            {
                // Gönderenin ilişkisi
                e.HasOne(pm => pm.Sender)
                    .WithMany(p => p.SentMessages)
                    .HasForeignKey(pm => pm.SenderId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Alıcının ilişkisi
                e.HasOne(pm => pm.Recipient)
                    .WithMany(p => p.ReceivedMessages)
                    .HasForeignKey(pm => pm.RecipientId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}