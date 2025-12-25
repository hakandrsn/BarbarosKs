# BarbarosKs - Ana Konsol Projesi

## Proje Açıklaması

BarbarosKs ana projesi, solution'ın entry point'i olarak tasarlanmış basit bir konsol uygulamasıdır. Bu proje, geliştirme sürecinde test amaçlı kullanılabilir veya batch işlemler için kullanılabilir. Ayrıca dokümantasyon ve script dosyalarını da barındırır.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **C# Console Application** - Uygulama türü

## Proje Yapısı

```
BarbarosKs/
├── Docs/                   # Dokümantasyon dosyaları
│   ├── API.md             # API dokümantasyonu
│   └── Database.md        # Veritabanı dokümantasyonu
├── Scripts/               # Yardımcı script'ler
│   └── DatabaseSetup.sql  # Veritabanı kurulum script'i
├── Program.cs            # Ana program dosyası
└── BarbarosKs.csproj     # Proje dosyası
```

## Program.cs İçeriği

```csharp
// See https://aka.ms/new-console-template for more information
Console.WriteLine("BarbarosKs Console Application");
Console.WriteLine("This is the main entry point for development and testing purposes.");
```

## Build ve Çalıştırma Komutları

### Development

```bash
# Projeyi build etmek için
dotnet build BarbarosKs/BarbarosKs.csproj

# Projeyi çalıştırmak için
dotnet run --project BarbarosKs/BarbarosKs.csproj

# Release modunda build
dotnet build BarbarosKs/BarbarosKs.csproj --configuration Release
```

### Executable Oluşturma

```bash
# Self-contained executable oluşturmak için
dotnet publish BarbarosKs/BarbarosKs.csproj --configuration Release --runtime win-x64 --self-contained --output ./publish/console

# Framework-dependent executable için
dotnet publish BarbarosKs/BarbarosKs.csproj --configuration Release --output ./publish/console-fd
```

## Kullanım Alanları

### 1. Development Testing
```csharp
// Program.cs içinde test kodları
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;

Console.WriteLine("Testing Domain Entities...");

var user = new User
{
    Id = Guid.NewGuid(),
    Username = "testuser",
    Email = "test@example.com",
    CreatedAt = DateTime.UtcNow
};

Console.WriteLine($"Created user: {user.Username}");
```

### 2. Database Seeding
```csharp
// Database seed işlemleri için
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services =>
    {
        // Services configuration
    })
    .Build();

// Seed operations
await SeedDatabaseAsync(host.Services);
```

### 3. Batch Operations
```csharp
// Toplu işlemler için
Console.WriteLine("Starting batch operations...");

// Player cleanup
await CleanupInactivePlayers();

// Battle results calculation
await CalculateBattleResults();

Console.WriteLine("Batch operations completed.");
```

## Dokümantasyon Dosyaları

### API.md
API endpoint'lerinin detaylı dokümantasyonu:

```markdown
# BarbarosKs API Documentation

## Authentication Endpoints

### POST /api/auth/login
Login endpoint for user authentication.

**Request Body:**
```json
{
  "username": "string",
  "password": "string",
  "rememberMe": boolean
}
```

**Response:**
```json
{
  "success": boolean,
  "token": "string",
  "refreshToken": "string",
  "expiresAt": "datetime",
  "user": {
    "id": "guid",
    "username": "string",
    "email": "string"
  }
}
```
```

### Database.md
Veritabanı şeması ve ilişkilerin dokümantasyonu:

```markdown
# BarbarosKs Database Documentation

## Tables

### Users
Primary table for user accounts.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | UUID | PRIMARY KEY | Unique identifier |
| Username | VARCHAR(50) | UNIQUE, NOT NULL | User's username |
| Email | VARCHAR(100) | UNIQUE, NOT NULL | User's email |
| PasswordHash | VARCHAR(255) | NOT NULL | Hashed password |
| Role | INTEGER | NOT NULL | User role (enum) |
| CreatedAt | TIMESTAMP | NOT NULL | Creation timestamp |
| IsActive | BOOLEAN | DEFAULT TRUE | Account status |

### Players
Game characters belonging to users.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| Id | UUID | PRIMARY KEY | Unique identifier |
| UserId | UUID | FOREIGN KEY | Reference to Users.Id |
| Name | VARCHAR(50) | UNIQUE, NOT NULL | Player name |
| Level | INTEGER | DEFAULT 1 | Player level |
| Experience | INTEGER | DEFAULT 0 | Experience points |
| Status | INTEGER | DEFAULT 0 | Player status (enum) |
```

## Scripts Klasörü

### DatabaseSetup.sql
Veritabanı kurulum script'i:

```sql
-- BarbarosKs Database Setup Script

-- Create database
CREATE DATABASE barbaros;

-- Use database
\c barbaros;

-- Create extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Create Users table
CREATE TABLE Users (
    Id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    Username VARCHAR(50) UNIQUE NOT NULL,
    Email VARCHAR(100) UNIQUE NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role INTEGER NOT NULL DEFAULT 0,
    CreatedAt TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    LastLoginAt TIMESTAMP,
    IsActive BOOLEAN NOT NULL DEFAULT TRUE
);

-- Create Players table
CREATE TABLE Players (
    Id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    UserId UUID NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    Name VARCHAR(50) UNIQUE NOT NULL,
    Level INTEGER NOT NULL DEFAULT 1,
    Experience INTEGER NOT NULL DEFAULT 0,
    Status INTEGER NOT NULL DEFAULT 0,
    CreatedAt TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    LastActiveAt TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Create indexes
CREATE INDEX idx_users_username ON Users(Username);
CREATE INDEX idx_users_email ON Users(Email);
CREATE INDEX idx_players_userid ON Players(UserId);
CREATE INDEX idx_players_name ON Players(Name);
CREATE INDEX idx_players_level ON Players(Level);

-- Insert admin user
INSERT INTO Users (Id, Username, Email, PasswordHash, Role, CreatedAt, IsActive)
VALUES (
    '11111111-1111-1111-1111-111111111111',
    'admin',
    'admin@barbarosks.com',
    '$2a$11$example.hash.here',
    2, -- Admin role
    CURRENT_TIMESTAMP,
    TRUE
);
```

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni Utility Ekleme

1. **Console Command Pattern**
   ```csharp
   public interface ICommand
   {
       string Name { get; }
       string Description { get; }
       Task ExecuteAsync(string[] args);
   }

   public class SeedDataCommand : ICommand
   {
       public string Name => "seed";
       public string Description => "Seeds the database with initial data";

       public async Task ExecuteAsync(string[] args)
       {
           Console.WriteLine("Seeding database...");
           // Implementation
       }
   }
   ```

2. **Command Registration**
   ```csharp
   var commands = new Dictionary<string, ICommand>
   {
       ["seed"] = new SeedDataCommand(),
       ["cleanup"] = new CleanupCommand(),
       ["migrate"] = new MigrateCommand()
   };

   if (args.Length > 0 && commands.TryGetValue(args[0], out var command))
   {
       await command.ExecuteAsync(args.Skip(1).ToArray());
   }
   ```

### Configuration Management

```csharp
// appsettings.json support
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: true)
    .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
    .AddEnvironmentVariables()
    .Build();
```

### Logging Setup

```csharp
// Logging configuration
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder
        .AddFilter("Microsoft", LogLevel.Warning)
        .AddFilter("System", LogLevel.Warning)
        .AddFilter("BarbarosKs", LogLevel.Debug)
        .AddConsole();
});

var logger = loggerFactory.CreateLogger<Program>();
logger.LogInformation("Application started");
```

## Örnek Kullanım Senaryoları

### 1. Database Migration Runner
```csharp
public static async Task RunMigrationsAsync()
{
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    
    using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    
    var migrationFiles = Directory.GetFiles("Scripts/Migrations", "*.sql")
                                 .OrderBy(f => f);
    
    foreach (var file in migrationFiles)
    {
        var sql = await File.ReadAllTextAsync(file);
        using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
        
        Console.WriteLine($"Applied migration: {Path.GetFileName(file)}");
    }
}
```

### 2. Performance Testing
```csharp
public static async Task RunPerformanceTestAsync()
{
    var stopwatch = Stopwatch.StartNew();
    
    // Test database operations
    await TestDatabasePerformance();
    
    // Test API endpoints
    await TestApiPerformance();
    
    stopwatch.Stop();
    Console.WriteLine($"Performance test completed in {stopwatch.ElapsedMilliseconds}ms");
}
```

### 3. Data Export/Import
```csharp
public static async Task ExportDataAsync(string format)
{
    switch (format.ToLower())
    {
        case "json":
            await ExportToJsonAsync();
            break;
        case "csv":
            await ExportToCsvAsync();
            break;
        case "xml":
            await ExportToXmlAsync();
            break;
        default:
            Console.WriteLine("Unsupported format. Use: json, csv, xml");
            break;
    }
}
```

## Best Practices

1. **Command Line Arguments**
   - Argument parsing için System.CommandLine kullanın
   - Help text'leri ekleyin
   - Validation yapın

2. **Error Handling**
   - Global exception handler ekleyin
   - User-friendly error message'ları gösterin
   - Exit code'ları kullanın

3. **Configuration**
   - Environment-specific configuration'ları destekleyin
   - Sensitive data'yı environment variable'larda tutun

4. **Logging**
   - Structured logging kullanın
   - Log level'ları uygun şekilde ayarlayın
   - File-based logging ekleyin production için

## Testing

### Unit Testing
```csharp
[Test]
public void Program_ValidArguments_ShouldExecuteCommand()
{
    // Arrange
    var args = new[] { "seed", "--environment", "test" };
    
    // Act & Assert
    Assert.DoesNotThrowAsync(() => Program.Main(args));
}
```

### Integration Testing
```csharp
[Test]
public async Task DatabaseSetup_ShouldCreateTables()
{
    // Arrange
    var connectionString = GetTestConnectionString();
    
    // Act
    await DatabaseSetup.RunAsync(connectionString);
    
    // Assert
    // Verify tables exist
}
```

Bu ana konsol projesi, geliştirme sürecinde yardımcı araçlar ve batch işlemler için kullanılabilir. Basit yapısı sayesinde hızlı test ve utility işlemleri için idealdir.
