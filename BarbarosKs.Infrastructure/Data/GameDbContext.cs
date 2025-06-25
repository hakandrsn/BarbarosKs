using BarbarosKs.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarbarosKs.Infrastructure.Data;

public class GameDbContext(DbContextOptions<GameDbContext> options) : DbContext(options)
{
    public DbSet<Account?> Account { get; set; }
    public DbSet<Player> Players { get; set; }

    public DbSet<Ship> Ships { get; set; }
    // public DbSet<Item> Items { get; set; } // Diğer entity'ler...

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Username'in benzersiz olmasını sağla
        modelBuilder.Entity<Account>()
            .HasIndex(p => p.Email)
            .IsUnique();
    }
}