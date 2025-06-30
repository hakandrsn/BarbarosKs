# BarbarosKs.Infrastructure - Infrastructure Katmanı Projesi

## Proje Açıklaması

BarbarosKs.Infrastructure, Clean Architecture'ın infrastructure katmanıdır. Bu katman, veritabanı erişimi, external service'ler, file system, email service'leri gibi dış dünya ile etkileşimleri yönetir. Application katmanında tanımlanan interface'lerin concrete implementation'larını içerir.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **Entity Framework Core** - ORM framework
- **Npgsql.EntityFrameworkCore.PostgreSQL** - PostgreSQL provider
- **Microsoft.Extensions.Configuration** - Configuration management
- **Microsoft.Extensions.DependencyInjection** - Dependency injection
- **Microsoft.Extensions.Logging** - Logging framework

## Proje Yapısı

```
BarbarosKs.Infrastructure/
├── Data/                    # Database context ve configuration
│   ├── ApplicationDbContext.cs # EF Core DbContext
│   ├── Configurations/      # Entity configurations
│   └── Seed/               # Database seeding
├── Repositories/           # Repository implementations
│   ├── BaseRepository.cs   # Generic repository base
│   ├── UserRepository.cs   # User repository
│   ├── PlayerRepository.cs # Player repository
│   └── ShipRepository.cs   # Ship repository
├── Services/              # External service implementations
│   ├── EmailService.cs    # Email service implementation
│   ├── FileService.cs     # File service implementation
│   └── CacheService.cs    # Cache service implementation
├── Migrations/            # EF Core migrations
├── Class1.cs             # Placeholder class
└── BarbarosKs.Infrastructure.csproj # Proje dosyası
```

## Önemli Bağımlılıklar

### NuGet Paketleri
- `Microsoft.EntityFrameworkCore` (9.0.6) - EF Core framework
- `Microsoft.EntityFrameworkCore.Design` (9.0.6) - EF Core design tools
- `Npgsql.EntityFrameworkCore.PostgreSQL` (9.0.6) - PostgreSQL provider
- `Microsoft.Extensions.Configuration` (9.0.6) - Configuration
- `Microsoft.Extensions.DependencyInjection` (9.0.6) - DI container

### Proje Referansları
- `BarbarosKs.Application` - Application interfaces
- `BarbarosKs.Domain` - Domain entities

## Database Context

### ApplicationDbContext
```csharp
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<Ship> Ships { get; set; }
    public DbSet<Guild> Guilds { get; set; }
    public DbSet<Battle> Battles { get; set; }
    public DbSet<Item> Items { get; set; }
    public DbSet<Quest> Quests { get; set; }
    public DbSet<Map> Maps { get; set; }
    public DbSet<Building> Buildings { get; set; }
    public DbSet<Resource> Resources { get; set; }
    public DbSet<Trade> Trades { get; set; }
    public DbSet<Alliance> Alliances { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Apply all configurations
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        
        // Seed data
        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        // Seed initial data
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Username = "admin",
                Email = "admin@barbarosks.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Role = UserRole.Admin,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            }
        );
    }
}
```

## Entity Configurations

### User Configuration
```csharp
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        
        builder.HasKey(u => u.Id);
        
        builder.Property(u => u.Username)
               .IsRequired()
               .HasMaxLength(50);
               
        builder.Property(u => u.Email)
               .IsRequired()
               .HasMaxLength(100);
               
        builder.Property(u => u.PasswordHash)
               .IsRequired()
               .HasMaxLength(255);
               
        builder.Property(u => u.Role)
               .HasConversion<int>();
               
        builder.HasIndex(u => u.Username).IsUnique();
        builder.HasIndex(u => u.Email).IsUnique();
    }
}
```

### Player Configuration
```csharp
public class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable("Players");
        
        builder.HasKey(p => p.Id);
        
        builder.Property(p => p.Name)
               .IsRequired()
               .HasMaxLength(50);
               
        builder.Property(p => p.Level)
               .IsRequired()
               .HasDefaultValue(1);
               
        builder.Property(p => p.Experience)
               .IsRequired()
               .HasDefaultValue(0);
               
        builder.Property(p => p.Status)
               .HasConversion<int>()
               .HasDefaultValue(PlayerStatus.Offline);
               
        builder.HasOne<User>()
               .WithMany()
               .HasForeignKey(p => p.UserId)
               .OnDelete(DeleteBehavior.Cascade);
               
        builder.HasIndex(p => p.Name).IsUnique();
    }
}
```

## Repository Implementations

### Base Repository
```csharp
public abstract class BaseRepository<T> : IRepository<T> where T : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<T> _dbSet;

    protected BaseRepository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public virtual async Task<T> UpdateAsync(T entity)
    {
        _dbSet.Update(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        var entity = await GetByIdAsync(id);
        if (entity != null)
        {
            _dbSet.Remove(entity);
            await _context.SaveChangesAsync();
        }
    }

    public virtual async Task<bool> ExistsAsync(Guid id)
    {
        return await _dbSet.FindAsync(id) != null;
    }
}
```

### Player Repository
```csharp
public class PlayerRepository : BaseRepository<Player>, IPlayerRepository
{
    public PlayerRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Player>> GetPlayersByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .Where(p => p.UserId == userId)
            .ToListAsync();
    }

    public async Task<Player?> GetPlayerByNameAsync(string name)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.Name == name);
    }

    public async Task<IEnumerable<Player>> GetOnlinePlayersAsync()
    {
        return await _dbSet
            .Where(p => p.Status == PlayerStatus.Online)
            .ToListAsync();
    }

    public async Task<IEnumerable<Player>> GetPlayersByLevelRangeAsync(int minLevel, int maxLevel)
    {
        return await _dbSet
            .Where(p => p.Level >= minLevel && p.Level <= maxLevel)
            .ToListAsync();
    }

    public async Task<bool> IsPlayerNameTakenAsync(string name)
    {
        return await _dbSet.AnyAsync(p => p.Name == name);
    }
}
```

## Build ve Çalıştırma Komutları

### Development

```bash
# Projeyi build etmek için
dotnet build BarbarosKs.Infrastructure/BarbarosKs.Infrastructure.csproj

# EF Core tools yüklemek için (global)
dotnet tool install --global dotnet-ef

# EF Core tools güncellemek için
dotnet tool update --global dotnet-ef
```

### Database Migration Komutları

```bash
# Yeni migration oluşturmak için
dotnet ef migrations add InitialCreate --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration'ları database'e uygulamak için
dotnet ef database update --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration'ları listelemek için
dotnet ef migrations list --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration'ı geri almak için
dotnet ef database update PreviousMigrationName --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration script oluşturmak için
dotnet ef migrations script --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI --output migration.sql

# Database'i silmek için
dotnet ef database drop --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI
```

### Database Seeding

```bash
# Seed data ile database oluşturmak için
dotnet ef database update --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Custom seed command çalıştırmak için
dotnet run --project BarbarosKs.WebAPI -- --seed
```

## External Services

### Email Service
```csharp
public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendWelcomeEmailAsync(string to, string username);
    Task SendPasswordResetEmailAsync(string to, string resetToken);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // SMTP implementation
        _logger.LogInformation("Sending email to {To} with subject {Subject}", to, subject);
        
        // Implementation details...
        await Task.CompletedTask;
    }

    public async Task SendWelcomeEmailAsync(string to, string username)
    {
        var subject = "Welcome to BarbarosKs!";
        var body = $"Welcome {username}! Your account has been created successfully.";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendPasswordResetEmailAsync(string to, string resetToken)
    {
        var subject = "Password Reset Request";
        var body = $"Your password reset token is: {resetToken}";
        await SendEmailAsync(to, subject, body);
    }
}
```

### Cache Service
```csharp
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    Task RemoveAsync(string key);
    Task<bool> ExistsAsync(string key);
}

public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<MemoryCacheService> _logger;

    public MemoryCacheService(IMemoryCache cache, ILogger<MemoryCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public Task<T?> GetAsync<T>(string key)
    {
        _cache.TryGetValue(key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        var options = new MemoryCacheEntryOptions();
        if (expiration.HasValue)
        {
            options.SetAbsoluteExpiration(expiration.Value);
        }

        _cache.Set(key, value, options);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        _cache.Remove(key);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key)
    {
        return Task.FromResult(_cache.TryGetValue(key, out _));
    }
}
```

## Dependency Injection Configuration

### Service Registration
```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IShipRepository, ShipRepository>();
        services.AddScoped<IGuildRepository, GuildRepository>();
        services.AddScoped<IBattleRepository, BattleRepository>();

        // Services
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IFileService, FileService>();
        services.AddSingleton<ICacheService, MemoryCacheService>();

        // Memory Cache
        services.AddMemoryCache();

        return services;
    }
}
```

## Connection String Configuration

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=barbaros;Username=postgres;Password=barbarosks",
    "RedisConnection": "localhost:6379"
  },
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromEmail": "noreply@barbarosks.com",
    "FromName": "BarbarosKs Team"
  }
}
```

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni Entity Eklerken

1. **Entity Configuration Oluşturma**
   ```csharp
   public class NewEntityConfiguration : IEntityTypeConfiguration<NewEntity>
   {
       public void Configure(EntityTypeBuilder<NewEntity> builder)
       {
           builder.ToTable("NewEntities");
           builder.HasKey(e => e.Id);
           // Diğer konfigürasyonlar...
       }
   }
   ```

2. **DbContext'e Ekleme**
   ```csharp
   public DbSet<NewEntity> NewEntities { get; set; }
   ```

3. **Migration Oluşturma**
   ```bash
   dotnet ef migrations add AddNewEntity --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI
   ```

### Repository Eklerken

1. **Interface Tanımlama** (Application katmanında)
   ```csharp
   public interface INewEntityRepository : IRepository<NewEntity>
   {
       Task<IEnumerable<NewEntity>> GetBySpecificCriteriaAsync(string criteria);
   }
   ```

2. **Implementation Oluşturma**
   ```csharp
   public class NewEntityRepository : BaseRepository<NewEntity>, INewEntityRepository
   {
       public NewEntityRepository(ApplicationDbContext context) : base(context) { }
       
       public async Task<IEnumerable<NewEntity>> GetBySpecificCriteriaAsync(string criteria)
       {
           return await _dbSet.Where(e => e.SomeProperty == criteria).ToListAsync();
       }
   }
   ```

3. **DI Container'a Kaydetme**
   ```csharp
   services.AddScoped<INewEntityRepository, NewEntityRepository>();
   ```

### Database Schema Değişiklikleri

1. **Entity Property Ekleme/Değiştirme**
   - Domain entity'sini güncelleyin
   - Entity configuration'ı güncelleyin
   - Migration oluşturun

2. **Index Ekleme**
   ```csharp
   builder.HasIndex(e => e.PropertyName);
   builder.HasIndex(e => new { e.Property1, e.Property2 }).IsUnique();
   ```

3. **Foreign Key İlişkileri**
   ```csharp
   builder.HasOne(e => e.RelatedEntity)
          .WithMany(r => r.Entities)
          .HasForeignKey(e => e.RelatedEntityId)
          .OnDelete(DeleteBehavior.Cascade);
   ```

### Performance Optimizations

1. **Query Optimization**
   ```csharp
   // Include related data
   return await _dbSet
       .Include(p => p.Ships)
       .Where(p => p.UserId == userId)
       .ToListAsync();

   // Projection for better performance
   return await _dbSet
       .Where(p => p.UserId == userId)
       .Select(p => new PlayerDto
       {
           Id = p.Id,
           Name = p.Name,
           Level = p.Level
       })
       .ToListAsync();
   ```

2. **Async Patterns**
   ```csharp
   // Use async methods
   public async Task<IEnumerable<Player>> GetPlayersAsync()
   {
       return await _dbSet.ToListAsync();
   }

   // Use ConfigureAwait(false) in libraries
   return await _dbSet.ToListAsync().ConfigureAwait(false);
   ```

## Testing Infrastructure

### In-Memory Database for Testing
```csharp
public class TestDbContextFactory
{
    public static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        
        return context;
    }
}
```

### Repository Testing
```csharp
[Test]
public async Task PlayerRepository_GetPlayersByUserId_ShouldReturnCorrectPlayers()
{
    // Arrange
    using var context = TestDbContextFactory.CreateInMemoryContext();
    var repository = new PlayerRepository(context);
    
    var userId = Guid.NewGuid();
    var player1 = new Player { Id = Guid.NewGuid(), UserId = userId, Name = "Player1" };
    var player2 = new Player { Id = Guid.NewGuid(), UserId = userId, Name = "Player2" };
    
    await context.Players.AddRangeAsync(player1, player2);
    await context.SaveChangesAsync();

    // Act
    var result = await repository.GetPlayersByUserIdAsync(userId);

    // Assert
    Assert.AreEqual(2, result.Count());
}
```

## Security Considerations

1. **SQL Injection Prevention**
   - EF Core parametrized queries kullanın
   - Raw SQL kullanırken parametre kullanın

2. **Connection String Security**
   - Production'da connection string'i encrypt edin
   - Environment variables kullanın

3. **Database Permissions**
   - Minimum gerekli izinleri verin
   - Separate user accounts kullanın

## Monitoring ve Logging

### Database Logging
```csharp
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    optionsBuilder.LogTo(Console.WriteLine, LogLevel.Information);
}
```

### Performance Monitoring
```csharp
public class PerformanceLoggingInterceptor : DbCommandInterceptor
{
    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Duration.TotalMilliseconds > 1000)
        {
            // Log slow queries
            Console.WriteLine($"Slow query detected: {command.CommandText} - {eventData.Duration.TotalMilliseconds}ms");
        }

        return await base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }
}
```

## Best Practices

1. **Repository Pattern**
   - Generic repository kullanın
   - Specific repository'ler için interface tanımlayın
   - Unit of Work pattern'i düşünün

2. **Entity Framework**
   - Change tracking'i optimize edin
   - AsNoTracking() kullanın read-only query'lerde
   - Bulk operations için özel çözümler kullanın

3. **Configuration**
   - Fluent API kullanın data annotations yerine
   - Entity configuration'ları ayrı sınıflarda tutun

4. **Migration Management**
   - Migration'ları version control'e ekleyin
   - Production migration'larını test edin
   - Rollback planı hazırlayın
