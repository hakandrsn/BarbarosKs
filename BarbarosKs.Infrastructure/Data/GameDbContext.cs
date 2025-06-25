using BarbarosKs.core.Enums;
using Microsoft.EntityFrameworkCore;
using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Infrastructure.Data;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options)
    {
    }

    // DbSets
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<Ship> Ships { get; set; }
    public DbSet<Item> Items { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<AccountLoginHistory> AccountLoginHistories { get; set; }
    public DbSet<EquipmentSlot> EquipmentSlots { get; set; }
    public DbSet<InventoryItem> InventoryItems { get; set; }
    public DbSet<ShipLog> ShipLogs { get; set; }
    public DbSet<ShipCrew> ShipCrews { get; set; }
    public DbSet<PlayerAchievement> PlayerAchievements { get; set; }
    public DbSet<PlayerFriend> PlayerFriends { get; set; }
    public DbSet<PlayerMessage> PlayerMessages { get; set; }
    public DbSet<Achievement> Achievements { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Account configuration
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Email).IsRequired().HasMaxLength(100);
            entity.Property(a => a.PasswordHash).IsRequired();
            entity.Property(a => a.CreatedAt).IsRequired();
            entity.Property(a => a.UpdatedAt).IsRequired();
            entity.Property(a => a.LastLoginDate).IsRequired();

            // Unique constraint for email
            entity.HasIndex(a => a.Email).IsUnique();
        });

        // Player configuration
        modelBuilder.Entity<Player>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Username).IsRequired().HasMaxLength(50);
            entity.Property(p => p.Level).HasDefaultValue(1);
            entity.Property(p => p.Experience).HasDefaultValue(0);
            entity.Property(p => p.Pearls).HasDefaultValue(0);
            entity.Property(p => p.Artifacts).HasDefaultValue(0);
            entity.Property(p => p.Victories).HasDefaultValue(0);
            entity.Property(p => p.Defeats).HasDefaultValue(0);
            entity.Property(p => p.IsOnline).HasDefaultValue(false);
            entity.Property(p => p.IsBanned).HasDefaultValue(false);
            entity.Property(p => p.IsLookingForCrew).HasDefaultValue(false);
            entity.Property(p => p.CreatedAt).IsRequired();
            entity.Property(p => p.UpdatedAt).IsRequired();
            entity.Property(p => p.LastActivity).IsRequired();

            // Unique constraint for username
            entity.HasIndex(p => p.Username).IsUnique();
        });

        // Ship configuration
        modelBuilder.Entity<Ship>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Level).HasDefaultValue(1);
            entity.Property(s => s.Experience).HasDefaultValue(0);
            entity.Property(s => s.BaseHullDurability).HasDefaultValue(1000);
            entity.Property(s => s.CurrentHullDurability).HasDefaultValue(1000);
            entity.Property(s => s.IsActive).HasDefaultValue(false);
            entity.Property(s => s.IsDocked).HasDefaultValue(true);
            entity.Property(s => s.IsInCombat).HasDefaultValue(false);
            entity.Property(s => s.IsRepairing).HasDefaultValue(false);
            entity.Property(s => s.CrewCapacity).HasDefaultValue(15);
            entity.Property(s => s.CurrentCrewCount).HasDefaultValue(2);
            entity.Property(s => s.CrewMorale).HasDefaultValue(100);
            entity.Property(s => s.Gold).HasDefaultValue(1000);
            entity.Property(s => s.MaxCargoCapacity).HasDefaultValue(50);
            entity.Property(s => s.MaxSupplies).HasDefaultValue(1000);
            entity.Property(s => s.CurrentSupplies).HasDefaultValue(1000);
            entity.Property(s => s.SupplyConsumptionRate).HasDefaultValue(1.0f);
            entity.Property(s => s.CreatedAt).IsRequired();
            entity.Property(s => s.UpdatedAt).IsRequired();
            entity.Property(s => s.PlayerId).IsRequired();
            entity.Property(s => s.CurrentPosition).IsRequired();
        });

        // Item configuration
        modelBuilder.Entity<Item>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Name).IsRequired().HasMaxLength(100);
            entity.Property(i => i.RequiredLevel).HasDefaultValue(1);
            entity.Property(i => i.Weight).HasDefaultValue(1);
            entity.Property(i => i.Value).HasDefaultValue(0);
            entity.Property(i => i.StatBonusesJson).HasDefaultValue("{}");

            // Enum configurations
            entity.Property(i => i.Category).HasConversion<int>();
            entity.Property(i => i.EquipmentSlot).HasConversion<int>();
            entity.Property(i => i.Rarity).HasConversion<int>();
        });

        // Role configuration
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Name).IsRequired().HasMaxLength(50);

            // Unique constraint for role name
            entity.HasIndex(r => r.Name).IsUnique();
        });

        // PlayerFriend configuration (Many-to-Many self-referencing)
        modelBuilder.Entity<PlayerFriend>(entity =>
        {
            entity.HasKey(pf => pf.Id);
            entity.Property(pf => pf.PlayerId).IsRequired();
            entity.Property(pf => pf.FriendId).IsRequired();
            entity.Property(pf => pf.CreatedAt).IsRequired();
            entity.Property(pf => pf.Status).HasDefaultValue(FriendshipStatus.Pending);

            // Composite index to prevent duplicate friendships
            entity.HasIndex(pf => new { pf.PlayerId, pf.FriendId }).IsUnique();
        });

        // PlayerMessage configuration
        modelBuilder.Entity<PlayerMessage>(entity =>
        {
            entity.HasKey(pm => pm.Id);
            entity.Property(pm => pm.SenderId).IsRequired();
            entity.Property(pm => pm.RecipientId).IsRequired();
            entity.Property(pm => pm.Content).IsRequired().HasMaxLength(1000);
            entity.Property(pm => pm.SentAt).IsRequired();
        });

        // PlayerAchievement configuration
        modelBuilder.Entity<PlayerAchievement>(entity =>
        {
            entity.HasKey(pa => pa.Id);
            entity.Property(pa => pa.PlayerId).IsRequired();
            entity.Property(pa => pa.AchievementKey).IsRequired();
            entity.Property(pa => pa.UnlockedAt).IsRequired();

            // Composite index to prevent duplicate achievements
            entity.HasIndex(pa => new { pa.PlayerId, pa.AchievementKey }).IsUnique();
        });

        // Achievement configuration
        modelBuilder.Entity<Achievement>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Name).IsRequired().HasMaxLength(100);
            entity.Property(a => a.Description).IsRequired().HasMaxLength(500);
            entity.Property(a => a.ArtifactsReward).HasDefaultValue(0);
            entity.Property(a => a.ExperienceReward).HasDefaultValue(0);
            entity.Property(a => a.PearlsReward).HasDefaultValue(0);
        });

        // Account - Player relationship (One-to-One)
        modelBuilder.Entity<Account>()
            .HasOne(a => a.Player)
            .WithOne(p => p.Account)
            .HasForeignKey<Player>(p => p.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        // Player - Ships relationship (One-to-Many)
        modelBuilder.Entity<Player>()
            .HasMany(p => p.Ships)
            .WithOne(s => s.Player)
            .HasForeignKey(s => s.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Player - ActiveShip relationship (One-to-One)
        modelBuilder.Entity<Player>()
            .HasOne(p => p.ActiveShip)
            .WithOne()
            .HasForeignKey<Player>(p => p.ActiveShipId)
            .OnDelete(DeleteBehavior.SetNull);

        // Player - Friends relationship (Many-to-Many through PlayerFriend)
        modelBuilder.Entity<Player>()
            .HasMany(p => p.Friends)
            .WithOne(pf => pf.Player)
            .HasForeignKey(pf => pf.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PlayerFriend>()
            .HasOne(pf => pf.Friend)
            .WithMany()
            .HasForeignKey(pf => pf.FriendId)
            .OnDelete(DeleteBehavior.Restrict);

        // Player - SentMessages relationship (One-to-Many)
        modelBuilder.Entity<Player>()
            .HasMany(p => p.SentMessages)
            .WithOne(pm => pm.Sender)
            .HasForeignKey(pm => pm.SenderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Player - ReceivedMessages relationship (One-to-Many)
        modelBuilder.Entity<Player>()
            .HasMany(p => p.ReceivedMessages)
            .WithOne(pm => pm.Recipient)
            .HasForeignKey(pm => pm.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Player - Achievements relationship (Many-to-Many through PlayerAchievement)
        modelBuilder.Entity<Player>()
            .HasMany(p => p.Achievements)
            .WithOne(pa => pa.Player)
            .HasForeignKey(pa => pa.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PlayerAchievement>()
            .HasOne(pa => pa.Achievement)
            .WithMany()
            .HasForeignKey(pa => pa.AchievementKey)
            .OnDelete(DeleteBehavior.Cascade);

        // Account - Roles relationship (Many-to-Many)
        modelBuilder.Entity<Account>()
            .HasMany(a => a.Roles)
            .WithMany(r => r.Accounts)
            .UsingEntity(j => j.ToTable("AccountRoles"));

        // Account - LoginHistory relationship (One-to-Many)
        modelBuilder.Entity<Account>()
            .HasMany(a => a.LoginHistory)
            .WithOne(h => h.Account)
            .HasForeignKey(h => h.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ship - Equipment relationship (One-to-Many)
        modelBuilder.Entity<Ship>()
            .HasMany(s => s.Equipment)
            .WithOne(e => e.Ship)
            .HasForeignKey(e => e.ShipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ship - Inventory relationship (One-to-Many)
        modelBuilder.Entity<Ship>()
            .HasMany(s => s.Inventory)
            .WithOne(i => i.Ship)
            .HasForeignKey(i => i.ShipId)
            .OnDelete(DeleteBehavior.Cascade);

        // AccountLoginHistory configuration
        modelBuilder.Entity<AccountLoginHistory>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.AccountId).IsRequired();
            entity.Property(h => h.LoginTime).IsRequired();
            entity.Property(h => h.IpAddress).IsRequired().HasMaxLength(50);
            entity.Property(h => h.UserAgent).HasMaxLength(500);
            entity.Property(h => h.IsSuccessful).IsRequired();
        });

        // Seed default roles
        modelBuilder.Entity<Role>().HasData(
            new Role { Id = 1, Name = "Player" },
            new Role { Id = 2, Name = "Admin" },
            new Role { Id = 3, Name = "Moderator" }
        );
    }
}