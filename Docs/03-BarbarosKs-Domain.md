# BarbarosKs.Domain - Domain Katmanı Projesi

## Proje Açıklaması

BarbarosKs.Domain, Clean Architecture prensiplerine uygun olarak tasarlanmış domain katmanıdır. Bu proje, iş kurallarını, domain entity'lerini, value object'leri ve domain service'lerini içerir. Diğer katmanlardan bağımsız olarak çalışır ve uygulamanın kalbidir.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **C# 12** - Programlama dili
- **Domain-Driven Design (DDD)** - Tasarım yaklaşımı

## Proje Yapısı

```
BarbarosKs.Domain/
├── Entities/               # Domain entity'leri
│   ├── User.cs            # Kullanıcı entity'si
│   ├── Player.cs          # Oyuncu entity'si
│   ├── Ship.cs            # Gemi entity'si
│   ├── Guild.cs           # Lonca entity'si
│   ├── Battle.cs          # Savaş entity'si
│   ├── Item.cs            # Eşya entity'si
│   ├── Quest.cs           # Görev entity'si
│   ├── Map.cs             # Harita entity'si
│   ├── Building.cs        # Yapı entity'si
│   ├── Resource.cs        # Kaynak entity'si
│   ├── Trade.cs           # Ticaret entity'si
│   ├── Alliance.cs        # İttifak entity'si
│   ├── Event.cs           # Etkinlik entity'si
│   ├── Notification.cs    # Bildirim entity'si
│   └── AuditLog.cs        # Denetim kaydı entity'si
├── Enums/                 # Domain enum'ları
│   ├── UserRole.cs        # Kullanıcı rolleri
│   ├── PlayerStatus.cs    # Oyuncu durumları
│   ├── ShipType.cs        # Gemi türleri
│   ├── ItemType.cs        # Eşya türleri
│   ├── QuestStatus.cs     # Görev durumları
│   ├── BattleStatus.cs    # Savaş durumları
│   ├── ResourceType.cs    # Kaynak türleri
│   └── BuildingType.cs    # Yapı türleri
└── BarbarosKs.Domain.csproj # Proje dosyası
```

## Domain Entity'leri

### Core Entities

#### User Entity
```csharp
public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; }
}
```

#### Player Entity
```csharp
public class Player
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; }
    public int Level { get; set; }
    public int Experience { get; set; }
    public PlayerStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastActiveAt { get; set; }
}
```

#### Ship Entity
```csharp
public class Ship
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public string Name { get; set; }
    public ShipType Type { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int AttackPower { get; set; }
    public int DefensePower { get; set; }
    public int Speed { get; set; }
}
```

### Game Mechanics Entities

#### Battle Entity
```csharp
public class Battle
{
    public Guid Id { get; set; }
    public Guid AttackerId { get; set; }
    public Guid DefenderId { get; set; }
    public BattleStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public Guid? WinnerId { get; set; }
}
```

#### Quest Entity
```csharp
public class Quest
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public QuestStatus Status { get; set; }
    public int RewardExperience { get; set; }
    public int RewardGold { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

## Domain Enums

### UserRole
```csharp
public enum UserRole
{
    Player = 0,
    Moderator = 1,
    Admin = 2,
    SuperAdmin = 3
}
```

### PlayerStatus
```csharp
public enum PlayerStatus
{
    Offline = 0,
    Online = 1,
    InBattle = 2,
    Trading = 3,
    Exploring = 4
}
```

### ShipType
```csharp
public enum ShipType
{
    Sloop = 0,
    Brigantine = 1,
    Frigate = 2,
    Galleon = 3,
    ManOfWar = 4
}
```

## Build ve Çalıştırma Komutları

### Development

```bash
# Projeyi build etmek için
dotnet build BarbarosKs.Domain/BarbarosKs.Domain.csproj

# Test çalıştırmak için (eğer test projesi varsa)
dotnet test BarbarosKs.Domain.Tests/BarbarosKs.Domain.Tests.csproj

# NuGet paketini oluşturmak için
dotnet pack BarbarosKs.Domain/BarbarosKs.Domain.csproj --configuration Release
```

### Code Analysis

```bash
# Code analysis çalıştırmak için
dotnet build BarbarosKs.Domain/BarbarosKs.Domain.csproj --verbosity normal

# StyleCop analizi için
dotnet build BarbarosKs.Domain/BarbarosKs.Domain.csproj -p:RunAnalyzersDuringBuild=true
```

## Domain Kuralları ve İş Mantığı

### Entity Kuralları

1. **Unique Constraints**
   - User.Username - Benzersiz olmalı
   - User.Email - Benzersiz olmalı
   - Player.Name - Oyuncu başına benzersiz olmalı

2. **Validation Rules**
   - Username: 3-20 karakter arası
   - Email: Geçerli email formatı
   - Player Name: 3-15 karakter arası
   - Ship Name: 3-25 karakter arası

3. **Business Rules**
   - Bir kullanıcı maksimum 3 oyuncu karakteri oluşturabilir
   - Oyuncu seviyesi 1-100 arası olmalı
   - Gemi sağlığı 0'dan küçük olamaz
   - Savaş durumu aktif olan oyuncular başka savaşa giremez

### Domain Events

```csharp
public abstract class DomainEvent
{
    public DateTime OccurredOn { get; protected set; }
    public Guid Id { get; protected set; }
    
    protected DomainEvent()
    {
        Id = Guid.NewGuid();
        OccurredOn = DateTime.UtcNow;
    }
}

public class PlayerLevelUpEvent : DomainEvent
{
    public Guid PlayerId { get; }
    public int NewLevel { get; }
    public int PreviousLevel { get; }
    
    public PlayerLevelUpEvent(Guid playerId, int newLevel, int previousLevel)
    {
        PlayerId = playerId;
        NewLevel = newLevel;
        PreviousLevel = previousLevel;
    }
}
```

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni Entity Eklerken

1. **Entity Sınıfı Oluşturma**
   ```csharp
   public class NewEntity
   {
       public Guid Id { get; set; }
       // Diğer özellikler
       public DateTime CreatedAt { get; set; }
       public DateTime UpdatedAt { get; set; }
   }
   ```

2. **Gerekli Enum'ları Ekleme**
   - Entity ile ilgili status, type vb. enum'ları ekleyin

3. **Validation Kuralları**
   - Entity'nin iş kurallarını belirleyin
   - Validation attribute'larını ekleyin

4. **İlişkiler**
   - Diğer entity'lerle olan ilişkileri tanımlayın
   - Foreign key'leri belirleyin

### Entity Değiştirirken

1. **Backward Compatibility**
   - Mevcut property'leri silmek yerine obsolete olarak işaretleyin
   - Database migration'ları düşünün

2. **Business Rules**
   - Değişikliğin iş kurallarını etkileyip etkilemediğini kontrol edin
   - Unit test'leri güncelleyin

3. **Dependencies**
   - Değişikliğin diğer katmanları nasıl etkilediğini kontrol edin
   - DTO'ları ve mapping'leri güncelleyin

### Enum Değiştirirken

1. **Yeni Değer Ekleme**
   ```csharp
   public enum ExampleEnum
   {
       ExistingValue1 = 0,
       ExistingValue2 = 1,
       NewValue = 2  // Yeni değeri sona ekleyin
   }
   ```

2. **Değer Silme**
   - Enum değerini silmek yerine `[Obsolete]` attribute'u kullanın
   - Database'de kullanılan değerleri kontrol edin

## Domain Services

Domain service'leri karmaşık iş mantığı için kullanılır:

```csharp
public interface IBattleService
{
    Task<Battle> StartBattleAsync(Guid attackerId, Guid defenderId);
    Task<BattleResult> ResolveBattleAsync(Guid battleId);
    Task<bool> CanPlayerStartBattleAsync(Guid playerId);
}

public class BattleService : IBattleService
{
    // Implementation
}
```

## Value Objects

Değer nesneleri için örnek:

```csharp
public class Coordinates : ValueObject
{
    public int X { get; }
    public int Y { get; }
    
    public Coordinates(int x, int y)
    {
        X = x;
        Y = y;
    }
    
    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return X;
        yield return Y;
    }
}
```

## Aggregate Roots

```csharp
public abstract class AggregateRoot<T> : Entity<T>
{
    private readonly List<DomainEvent> _domainEvents = new();
    
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    
    protected void AddDomainEvent(DomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }
    
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
```

## Testing

### Unit Test Örneği

```csharp
[Test]
public void Player_LevelUp_ShouldIncreaseLevel()
{
    // Arrange
    var player = new Player { Level = 5, Experience = 1000 };
    
    // Act
    player.LevelUp();
    
    // Assert
    Assert.AreEqual(6, player.Level);
}
```

## Best Practices

1. **Entity Design**
   - Entity'ler anemic model olmamalı
   - İş mantığını entity içinde tutun
   - Encapsulation prensiplerini uygulayın

2. **Enum Usage**
   - Magic number'lar yerine enum kullanın
   - Enum değerlerini explicit olarak belirleyin

3. **Domain Events**
   - Side effect'ler için domain event'leri kullanın
   - Event'leri aggregate root'larda yönetin

4. **Validation**
   - Domain kurallarını entity içinde validate edin
   - Invariant'ları koruyun

5. **Dependencies**
   - Domain katmanı diğer katmanlara bağımlı olmamalı
   - Interface'leri domain katmanında tanımlayın
