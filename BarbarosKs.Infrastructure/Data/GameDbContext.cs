using Microsoft.EntityFrameworkCore;
using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Infrastructure.Data
{
    public class GameDbContext(DbContextOptions<GameDbContext> options) : DbContext(options)
    {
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

        // Cannonball System
        public DbSet<Cannonballs> Cannonballs { get; set; }
        public DbSet<ShipCannonballs> ShipCannonballs { get; set; }

        // Crew System
        public DbSet<CrewType> CrewTypes { get; set; }
        public DbSet<ShipCrewInventory> ShipCrewInventories { get; set; }

        // Server Management
        public DbSet<Server> Servers { get; set; }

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

            modelBuilder.Entity<Item>(e => e.HasIndex(i => i.Name).IsUnique());

            // Server Management indexes
            modelBuilder.Entity<Server>(e => e.HasIndex(s => s.Name).IsUnique());
            modelBuilder.Entity<Server>(e => e.HasIndex(s => new { s.HostName, s.Port }).IsUnique());
            modelBuilder.Entity<Server>(e => e.HasIndex(s => s.IsActive));
            modelBuilder.Entity<Server>(e => e.HasIndex(s => s.IsHealthy));
            modelBuilder.Entity<Server>(e => e.HasIndex(s => s.Region));

            // InventoryItem için unique constraint kaldırıldı - stack-based sistem için
            // modelBuilder.Entity<InventoryItem>(e => e.HasIndex(i => new { i.ShipId, i.ItemId }).IsUnique());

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

            // Player configurations
            modelBuilder.Entity<Player>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Username).IsRequired().HasMaxLength(50);
            });

            // Ship configurations
            modelBuilder.Entity<Ship>(entity =>
            {
                entity.HasKey(s => s.Id);
                entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
                entity.HasOne(s => s.Player)
                    .WithMany(p => p.Ships)
                    .HasForeignKey(s => s.PlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // CannonballType configurations
            modelBuilder.Entity<Cannonballs>(entity =>
            {
                entity.HasKey(ct => ct.Id);
                entity.Property(ct => ct.Code).IsRequired();
                entity.Property(ct => ct.Name).IsRequired().HasMaxLength(50);
                entity.Property(ct => ct.Description).IsRequired().HasMaxLength(200);

                // Code field için unique index
                entity.HasIndex(ct => ct.Code).IsUnique();

                // Name field için unique index (aynı isimde cannonball olmasın)
                entity.HasIndex(ct => ct.Name).IsUnique();
            });

            // ShipCannonballInventory configurations
            modelBuilder.Entity<ShipCannonballs>(entity =>
            {
                entity.HasKey(sc => new { sc.ShipId, sc.CannonballCode }); // Composite Key
                entity.Property(sci => sci.Quantity).IsRequired();

                // Foreign key relationships
                entity.HasOne(sci => sci.Ship)
                    .WithMany(s => s.ShipCannonballs)
                    .HasForeignKey(sci => sci.ShipId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(sci => sci.Cannonballs) // ShipCannonballs, bir Cannonballs'a sahiptir.
                    .WithMany() // Cannonballs'ın ters bir koleksiyonu yoktur.
                    .HasForeignKey(sci =>
                        sci.CannonballCode) // Yabancı anahtar olarak 'CannonballCode' kolonunu kullan.
                    .HasPrincipalKey(c => c.Code) // Bu anahtarı, Cannonballs tablosundaki 'Code' kolonuna bağla.
                    .OnDelete(DeleteBehavior.Restrict);

                // Composite unique index - Bir ship'te aynı cannonball tipinden sadece bir kayıt olsun
                entity.HasIndex(sci => new { sci.ShipId, sci.CannonballCode }).IsUnique();
            });

            // CrewType configurations
            modelBuilder.Entity<CrewType>(entity =>
            {
                entity.HasKey(ct => ct.Id);
                entity.Property(ct => ct.Code).IsRequired();
                entity.Property(ct => ct.Name).IsRequired().HasMaxLength(100);
                entity.Property(ct => ct.Description).IsRequired().HasMaxLength(500);
                entity.Property(ct => ct.Role).IsRequired();
                entity.Property(ct => ct.Tier).IsRequired();
                entity.Property(ct => ct.Rarity).IsRequired();

                // Code field için unique index
                entity.HasIndex(ct => ct.Code).IsUnique();

                // Name field için unique index (aynı isimde crew olmasın)
                entity.HasIndex(ct => ct.Name).IsUnique();

                // Role ve Tier kombinasyonu için index (performance için)
                entity.HasIndex(ct => new { ct.Role, ct.Tier });
            });

            // ShipCrewInventory configurations
            modelBuilder.Entity<ShipCrewInventory>(entity =>
            {
                entity.HasKey(sci => sci.Id);
                entity.Property(sci => sci.Quantity).IsRequired();
                entity.Property(sci => sci.CreatedAt).IsRequired();
                entity.Property(sci => sci.UpdatedAt).IsRequired();

                // Foreign key relationships
                entity.HasOne(sci => sci.Ship)
                    .WithMany(s => s.CrewInventory)
                    .HasForeignKey(sci => sci.ShipId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(sci => sci.CrewType)
                    .WithMany()
                    .HasForeignKey(sci => sci.CrewTypeId)
                    .OnDelete(DeleteBehavior.Restrict); // Crew tipi silinirse inventory'de kalması için

                // Composite unique index - Bir ship'te aynı crew tipinden sadece bir kayıt olsun
                entity.HasIndex(sci => new { sci.ShipId, sci.CrewTypeId }).IsUnique();
            });
        }
    }
}