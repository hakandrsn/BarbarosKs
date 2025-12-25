# BarbarosKs.Shared.DTOs - Paylaşılan Veri Transfer Objeleri

## Proje Açıklaması

BarbarosKs.Shared.DTOs, tüm katmanlar arasında veri transferi için kullanılan Data Transfer Object'leri (DTO) içeren paylaşılan kütüphanedir. Bu proje, API request/response modelleri, client-server iletişimi için gerekli veri yapıları ve serialization için optimize edilmiş sınıfları barındırır.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **System.ComponentModel.DataAnnotations** - Validation attributes
- **Newtonsoft.Json** - JSON serialization attributes

## Proje Yapısı

```
BarbarosKs.Shared.DTOs/
├── DTOs/                    # DTO sınıfları
│   ├── Auth/               # Authentication DTO'ları
│   │   ├── LoginRequest.cs
│   │   ├── LoginResponse.cs
│   │   ├── RegisterRequest.cs
│   │   └── RegisterResponse.cs
│   ├── Player/             # Player DTO'ları
│   │   ├── PlayerDto.cs
│   │   ├── CreatePlayerRequest.cs
│   │   ├── UpdatePlayerRequest.cs
│   │   └── PlayerSummaryDto.cs
│   ├── Ship/               # Ship DTO'ları
│   │   ├── ShipDto.cs
│   │   ├── CreateShipRequest.cs
│   │   └── ShipBattleDto.cs
│   ├── Battle/             # Battle DTO'ları
│   │   ├── BattleDto.cs
│   │   ├── BattleResultDto.cs
│   │   └── StartBattleRequest.cs
│   ├── Guild/              # Guild DTO'ları
│   ├── Trade/              # Trade DTO'ları
│   ├── Quest/              # Quest DTO'ları
│   ├── Map/                # Map DTO'ları
│   ├── Common/             # Ortak DTO'lar
│   │   ├── ApiResponse.cs
│   │   ├── PagedResult.cs
│   │   └── ErrorDto.cs
│   └── GameServer/         # Game Server DTO'ları
│       ├── GameMessage.cs
│       ├── PlayerAction.cs
│       └── WorldUpdate.cs
└── BarbarosKs.Shared.DTOs.csproj # Proje dosyası
```

## Önemli Bağımlılıklar

### NuGet Paketleri
- `System.ComponentModel.DataAnnotations` - Validation attributes
- `Newtonsoft.Json` - JSON serialization

## Authentication DTOs

### LoginRequest
```csharp
public class LoginRequest
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = false;
}
```

### LoginResponse
```csharp
public class LoginResponse
{
    public bool Success { get; set; }
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}
```

### RegisterRequest
```csharp
public class RegisterRequest
{
    [Required(ErrorMessage = "Username is required")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers and underscores")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]", 
        ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, one number and one special character")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password confirmation is required")]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
```

## Player DTOs

### PlayerDto
```csharp
public class PlayerDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public int Experience { get; set; }
    public int ExperienceToNextLevel { get; set; }
    public string Status { get; set; } = string.Empty;
    public int StatusValue { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastActiveAt { get; set; }
    public List<ShipDto> Ships { get; set; } = new();
    public PlayerStatsDto Stats { get; set; } = new();
}
```

### CreatePlayerRequest
```csharp
public class CreatePlayerRequest
{
    [Required(ErrorMessage = "Player name is required")]
    [StringLength(15, MinimumLength = 3, ErrorMessage = "Player name must be between 3 and 15 characters")]
    [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Player name can only contain letters, numbers and underscores")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "Starting level must be between 1 and 10")]
    public int StartingLevel { get; set; } = 1;

    public string? Description { get; set; }
}
```

### PlayerStatsDto
```csharp
public class PlayerStatsDto
{
    public int TotalBattles { get; set; }
    public int BattlesWon { get; set; }
    public int BattlesLost { get; set; }
    public double WinRate { get; set; }
    public int TotalGold { get; set; }
    public int TotalExperience { get; set; }
    public int QuestsCompleted { get; set; }
    public DateTime LastBattleAt { get; set; }
}
```

## Ship DTOs

### ShipDto
```csharp
public class ShipDto
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int TypeValue { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int AttackPower { get; set; }
    public int DefensePower { get; set; }
    public int Speed { get; set; }
    public double HealthPercentage { get; set; }
    public bool IsDestroyed { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ItemDto> Equipment { get; set; } = new();
}
```

### CreateShipRequest
```csharp
public class CreateShipRequest
{
    [Required(ErrorMessage = "Ship name is required")]
    [StringLength(25, MinimumLength = 3, ErrorMessage = "Ship name must be between 3 and 25 characters")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ship type is required")]
    [Range(0, 4, ErrorMessage = "Invalid ship type")]
    public int ShipType { get; set; }

    public Guid PlayerId { get; set; }
}
```

## Battle DTOs

### BattleDto
```csharp
public class BattleDto
{
    public Guid Id { get; set; }
    public PlayerSummaryDto Attacker { get; set; } = new();
    public PlayerSummaryDto Defender { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public int StatusValue { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public PlayerSummaryDto? Winner { get; set; }
    public List<BattleActionDto> Actions { get; set; } = new();
    public BattleResultDto? Result { get; set; }
}
```

### StartBattleRequest
```csharp
public class StartBattleRequest
{
    [Required(ErrorMessage = "Attacker ID is required")]
    public Guid AttackerId { get; set; }

    [Required(ErrorMessage = "Defender ID is required")]
    public Guid DefenderId { get; set; }

    public string? BattleType { get; set; } = "Standard";
    public Dictionary<string, object> BattleSettings { get; set; } = new();
}
```

## Game Server DTOs

### GameMessage
```csharp
public class GameMessage
{
    [JsonProperty("type")]
    public string Type { get; set; } = string.Empty;

    [JsonProperty("playerId")]
    public Guid PlayerId { get; set; }

    [JsonProperty("data")]
    public object Data { get; set; } = new();

    [JsonProperty("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [JsonProperty("messageId")]
    public Guid MessageId { get; set; } = Guid.NewGuid();
}
```

### PlayerAction
```csharp
public class PlayerAction
{
    public string ActionType { get; set; } = string.Empty;
    public Guid PlayerId { get; set; }
    public Dictionary<string, object> Parameters { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
```

### WorldUpdate
```csharp
public class WorldUpdate
{
    public List<PlayerPositionDto> PlayerPositions { get; set; } = new();
    public List<BattleDto> ActiveBattles { get; set; } = new();
    public List<EventDto> WorldEvents { get; set; } = new();
    public DateTime UpdateTime { get; set; } = DateTime.UtcNow;
    public int TickNumber { get; set; }
}
```

## Common DTOs

### ApiResponse
```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static ApiResponse<T> SuccessResult(T data, string message = "")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Data = data,
            Message = message
        };
    }

    public static ApiResponse<T> ErrorResult(string message, List<string>? errors = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Errors = errors ?? new List<string>()
        };
    }
}
```

### PagedResult
```csharp
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }

    public PagedResult(List<T> items, int totalCount, int pageNumber, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        PageNumber = pageNumber;
        PageSize = pageSize;
        TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        HasPreviousPage = pageNumber > 1;
        HasNextPage = pageNumber < TotalPages;
    }
}
```

## Build ve Çalıştırma Komutları

### Development

```bash
# Projeyi build etmek için
dotnet build BarbarosKs.Shared.DTOs/BarbarosKs.Shared.DTOs.csproj

# NuGet paketi oluşturmak için
dotnet pack BarbarosKs.Shared.DTOs/BarbarosKs.Shared.DTOs.csproj --configuration Release

# Test çalıştırmak için (eğer test projesi varsa)
dotnet test BarbarosKs.Shared.DTOs.Tests/BarbarosKs.Shared.DTOs.Tests.csproj
```

### Package Management

```bash
# Validation paketini eklemek için
dotnet add BarbarosKs.Shared.DTOs/BarbarosKs.Shared.DTOs.csproj package System.ComponentModel.DataAnnotations

# JSON serialization için
dotnet add BarbarosKs.Shared.DTOs/BarbarosKs.Shared.DTOs.csproj package Newtonsoft.Json
```

## Validation Attributes

### Custom Validation Attributes
```csharp
public class PlayerNameValidationAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string playerName)
            return false;

        // Check for reserved names
        var reservedNames = new[] { "admin", "moderator", "system", "bot" };
        if (reservedNames.Contains(playerName.ToLower()))
            return false;

        // Check for profanity (simplified)
        var profanityWords = new[] { "badword1", "badword2" };
        if (profanityWords.Any(word => playerName.ToLower().Contains(word)))
            return false;

        return true;
    }

    public override string FormatErrorMessage(string name)
    {
        return $"The {name} contains invalid content or is reserved.";
    }
}
```

### Usage Example
```csharp
public class CreatePlayerRequest
{
    [Required]
    [StringLength(15, MinimumLength = 3)]
    [PlayerNameValidation]
    public string Name { get; set; } = string.Empty;
}
```

## JSON Serialization

### Custom JSON Converters
```csharp
public class GuidConverter : JsonConverter<Guid>
{
    public override void WriteJson(JsonWriter writer, Guid value, JsonSerializer serializer)
    {
        writer.WriteValue(value.ToString());
    }

    public override Guid ReadJson(JsonReader reader, Type objectType, Guid existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.Value is string stringValue && Guid.TryParse(stringValue, out var guid))
        {
            return guid;
        }
        return Guid.Empty;
    }
}
```

### DateTime Formatting
```csharp
public class CustomDateTimeConverter : JsonConverter<DateTime>
{
    private const string DateFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";

    public override void WriteJson(JsonWriter writer, DateTime value, JsonSerializer serializer)
    {
        writer.WriteValue(value.ToString(DateFormat));
    }

    public override DateTime ReadJson(JsonReader reader, Type objectType, DateTime existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        if (reader.Value is string stringValue && DateTime.TryParseExact(stringValue, DateFormat, null, DateTimeStyles.None, out var dateTime))
        {
            return dateTime;
        }
        return DateTime.MinValue;
    }
}
```

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni DTO Eklerken

1. **Naming Convention**
   ```csharp
   // Request DTO'ları için
   public class CreateEntityRequest { }
   public class UpdateEntityRequest { }
   public class DeleteEntityRequest { }

   // Response DTO'ları için
   public class EntityDto { }
   public class EntitySummaryDto { }
   public class EntityDetailDto { }
   ```

2. **Validation Attributes**
   ```csharp
   public class NewEntityRequest
   {
       [Required(ErrorMessage = "Field is required")]
       [StringLength(100, MinimumLength = 3, ErrorMessage = "Length must be between 3 and 100")]
       public string Name { get; set; } = string.Empty;

       [Range(1, 100, ErrorMessage = "Value must be between 1 and 100")]
       public int Value { get; set; }
   }
   ```

3. **JSON Attributes**
   ```csharp
   public class EntityDto
   {
       [JsonProperty("id")]
       public Guid Id { get; set; }

       [JsonProperty("name")]
       public string Name { get; set; } = string.Empty;

       [JsonIgnore]
       public string InternalProperty { get; set; } = string.Empty;
   }
   ```

### Mevcut DTO Değiştirirken

1. **Backward Compatibility**
   ```csharp
   public class PlayerDto
   {
       public Guid Id { get; set; }
       public string Name { get; set; } = string.Empty;
       
       // Yeni property eklerken nullable yapın
       public string? NewProperty { get; set; }
       
       // Eski property'leri obsolete olarak işaretleyin
       [Obsolete("Use NewPropertyName instead")]
       public string? OldProperty { get; set; }
   }
   ```

2. **Version Management**
   ```csharp
   public class PlayerDtoV1
   {
       // V1 properties
   }

   public class PlayerDtoV2 : PlayerDtoV1
   {
       // V2 additional properties
   }
   ```

### API Contract Changes

1. **Breaking Changes**
   - Property name değişiklikleri
   - Property type değişiklikleri
   - Required field ekleme
   - Property silme

2. **Non-Breaking Changes**
   - Yeni optional property ekleme
   - Validation rule gevşetme
   - Default value ekleme

## Testing DTOs

### Validation Testing
```csharp
[Test]
public void CreatePlayerRequest_InvalidName_ShouldFailValidation()
{
    // Arrange
    var request = new CreatePlayerRequest
    {
        Name = "ab", // Too short
        StartingLevel = 1
    };

    var context = new ValidationContext(request);
    var results = new List<ValidationResult>();

    // Act
    var isValid = Validator.TryValidateObject(request, context, results, true);

    // Assert
    Assert.IsFalse(isValid);
    Assert.IsTrue(results.Any(r => r.MemberNames.Contains(nameof(CreatePlayerRequest.Name))));
}
```

### Serialization Testing
```csharp
[Test]
public void PlayerDto_Serialization_ShouldPreserveData()
{
    // Arrange
    var player = new PlayerDto
    {
        Id = Guid.NewGuid(),
        Name = "TestPlayer",
        Level = 5
    };

    // Act
    var json = JsonConvert.SerializeObject(player);
    var deserializedPlayer = JsonConvert.DeserializeObject<PlayerDto>(json);

    // Assert
    Assert.AreEqual(player.Id, deserializedPlayer.Id);
    Assert.AreEqual(player.Name, deserializedPlayer.Name);
    Assert.AreEqual(player.Level, deserializedPlayer.Level);
}
```

## Best Practices

1. **DTO Design**
   - DTO'lar sadece veri taşımalı, business logic içermemeli
   - Immutable property'ler kullanın mümkün olduğunda
   - Validation attribute'larını kullanın

2. **Naming**
   - Consistent naming convention kullanın
   - Request/Response suffix'lerini kullanın
   - Domain entity'lerinden farklı isimler kullanın

3. **Validation**
   - Client-side ve server-side validation için aynı attribute'ları kullanın
   - Custom validation attribute'ları oluşturun complex rules için
   - Error message'ları user-friendly yapın

4. **Serialization**
   - JSON property name'leri camelCase yapın
   - Sensitive data'yı JsonIgnore ile gizleyin
   - Custom converter'ları kullanın complex type'lar için

5. **Versioning**
   - Breaking change'ler için yeni DTO version'ları oluşturun
   - Obsolete attribute'unu kullanın deprecated property'ler için
   - API versioning strategy'si belirleyin
