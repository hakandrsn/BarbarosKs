# BarbarosKs.Application - Application Katmanı Projesi

## Proje Açıklaması

BarbarosKs.Application, Clean Architecture'ın application katmanıdır. Bu katman, use case'leri, application service'leri, CQRS pattern'ini ve business logic orchestration'ını içerir. Domain katmanını kullanır ancak infrastructure detaylarından bağımsızdır.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **MediatR** - CQRS ve Mediator pattern implementation
- **FluentValidation** - Input validation
- **AutoMapper** - Object mapping
- **Microsoft.Extensions.DependencyInjection** - Dependency injection

## Proje Yapısı

```
BarbarosKs.Application/
├── Features/              # Feature-based organization
│   ├── Auth/             # Authentication features
│   │   ├── Commands/     # Authentication commands
│   │   ├── Queries/      # Authentication queries
│   │   └── Handlers/     # Authentication handlers
│   ├── Players/          # Player management features
│   │   ├── Commands/     # Player commands
│   │   ├── Queries/      # Player queries
│   │   └── Handlers/     # Player handlers
│   ├── Ships/            # Ship management features
│   ├── Battles/          # Battle system features
│   ├── Guilds/           # Guild management features
│   └── Trading/          # Trading system features
├── Interfaces/           # Application interfaces
│   ├── IAuthService.cs   # Authentication service interface
│   ├── IPlayerService.cs # Player service interface
│   └── IGameService.cs   # Game service interface
├── Common/               # Shared application components
│   ├── Behaviors/        # MediatR behaviors
│   ├── Exceptions/       # Application exceptions
│   ├── Mappings/         # AutoMapper profiles
│   └── Validators/       # FluentValidation validators
└── BarbarosKs.Application.csproj # Proje dosyası
```

## Önemli Bağımlılıklar

### NuGet Paketleri
- `MediatR` - CQRS pattern implementation
- `FluentValidation` - Input validation
- `AutoMapper` - Object-to-object mapping
- `Microsoft.Extensions.DependencyInjection` - DI container

### Proje Referansları
- `BarbarosKs.Domain` - Domain entities ve business rules

## CQRS Pattern Implementation

### Command Example
```csharp
public class CreatePlayerCommand : IRequest<CreatePlayerResponse>
{
    public string Name { get; set; }
    public Guid UserId { get; set; }
    public int StartingLevel { get; set; } = 1;
}

public class CreatePlayerResponse
{
    public Guid PlayerId { get; set; }
    public string Name { get; set; }
    public int Level { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

### Query Example
```csharp
public class GetPlayerByIdQuery : IRequest<GetPlayerByIdResponse>
{
    public Guid PlayerId { get; set; }
}

public class GetPlayerByIdResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public int Level { get; set; }
    public int Experience { get; set; }
    public PlayerStatus Status { get; set; }
}
```

### Handler Example
```csharp
public class CreatePlayerHandler : IRequestHandler<CreatePlayerCommand, CreatePlayerResponse>
{
    private readonly IPlayerRepository _playerRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreatePlayerCommand> _validator;

    public CreatePlayerHandler(
        IPlayerRepository playerRepository,
        IMapper mapper,
        IValidator<CreatePlayerCommand> validator)
    {
        _playerRepository = playerRepository;
        _mapper = mapper;
        _validator = validator;
    }

    public async Task<CreatePlayerResponse> Handle(CreatePlayerCommand request, CancellationToken cancellationToken)
    {
        // Validation
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        // Business logic
        var player = new Player
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            UserId = request.UserId,
            Level = request.StartingLevel,
            Experience = 0,
            Status = PlayerStatus.Offline,
            CreatedAt = DateTime.UtcNow,
            LastActiveAt = DateTime.UtcNow
        };

        await _playerRepository.AddAsync(player);
        
        return _mapper.Map<CreatePlayerResponse>(player);
    }
}
```

## Application Services

### IAuthService Interface
```csharp
public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginRequest request);
    Task<AuthResult> RegisterAsync(RegisterRequest request);
    Task<AuthResult> RefreshTokenAsync(RefreshTokenRequest request);
    Task<bool> ValidateTokenAsync(string token);
    Task LogoutAsync(Guid userId);
}
```

### IPlayerService Interface
```csharp
public interface IPlayerService
{
    Task<PlayerDto> CreatePlayerAsync(CreatePlayerRequest request);
    Task<PlayerDto> GetPlayerAsync(Guid playerId);
    Task<IEnumerable<PlayerDto>> GetPlayersByUserAsync(Guid userId);
    Task<PlayerDto> UpdatePlayerAsync(UpdatePlayerRequest request);
    Task DeletePlayerAsync(Guid playerId);
    Task<bool> PlayerExistsAsync(Guid playerId);
}
```

## Build ve Çalıştırma Komutları

### Development

```bash
# Projeyi build etmek için
dotnet build BarbarosKs.Application/BarbarosKs.Application.csproj

# Test çalıştırmak için
dotnet test BarbarosKs.Application.Tests/BarbarosKs.Application.Tests.csproj

# Code coverage raporu için
dotnet test BarbarosKs.Application.Tests/BarbarosKs.Application.Tests.csproj --collect:"XPlat Code Coverage"
```

### Package Management

```bash
# NuGet paketlerini restore etmek için
dotnet restore BarbarosKs.Application/BarbarosKs.Application.csproj

# Paket güncellemek için
dotnet add BarbarosKs.Application/BarbarosKs.Application.csproj package MediatR --version 12.0.0

# Paket kaldırmak için
dotnet remove BarbarosKs.Application/BarbarosKs.Application.csproj package PackageName
```

## Validation Implementation

### FluentValidation Example
```csharp
public class CreatePlayerCommandValidator : AbstractValidator<CreatePlayerCommand>
{
    public CreatePlayerCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Player name is required")
            .Length(3, 15).WithMessage("Player name must be between 3 and 15 characters")
            .Matches("^[a-zA-Z0-9_]+$").WithMessage("Player name can only contain letters, numbers and underscores");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.StartingLevel)
            .GreaterThan(0).WithMessage("Starting level must be greater than 0")
            .LessThanOrEqualTo(10).WithMessage("Starting level cannot exceed 10");
    }
}
```

## AutoMapper Configuration

### Mapping Profile Example
```csharp
public class PlayerMappingProfile : Profile
{
    public PlayerMappingProfile()
    {
        CreateMap<Player, PlayerDto>()
            .ForMember(dest => dest.StatusName, opt => opt.MapFrom(src => src.Status.ToString()));

        CreateMap<CreatePlayerCommand, Player>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.Experience, opt => opt.MapFrom(src => 0))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => PlayerStatus.Offline));

        CreateMap<Player, CreatePlayerResponse>();
    }
}
```

## Exception Handling

### Custom Exceptions
```csharp
public class ApplicationException : Exception
{
    public ApplicationException(string message) : base(message) { }
    public ApplicationException(string message, Exception innerException) : base(message, innerException) { }
}

public class ValidationException : ApplicationException
{
    public IEnumerable<ValidationFailure> Errors { get; }

    public ValidationException(IEnumerable<ValidationFailure> errors) 
        : base("Validation failed")
    {
        Errors = errors;
    }
}

public class NotFoundException : ApplicationException
{
    public NotFoundException(string entityName, object key) 
        : base($"{entityName} with key '{key}' was not found") { }
}

public class BusinessRuleException : ApplicationException
{
    public BusinessRuleException(string message) : base(message) { }
}
```

## MediatR Behaviors

### Validation Behavior
```csharp
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var validationResults = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken)));
            var failures = validationResults.SelectMany(r => r.Errors).Where(f => f != null).ToList();

            if (failures.Count != 0)
                throw new ValidationException(failures);
        }

        return await next();
    }
}
```

### Logging Behavior
```csharp
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        
        _logger.LogInformation("Handling {RequestName}", requestName);
        
        var stopwatch = Stopwatch.StartNew();
        var response = await next();
        stopwatch.Stop();
        
        _logger.LogInformation("Handled {RequestName} in {ElapsedMilliseconds}ms", requestName, stopwatch.ElapsedMilliseconds);
        
        return response;
    }
}
```

## Dependency Injection Configuration

### Service Registration
```csharp
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        services.AddAutoMapper(Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IGameService, GameService>();
        
        return services;
    }
}
```

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni Feature Eklerken

1. **Feature Klasörü Oluşturma**
   ```
   Features/
   └── NewFeature/
       ├── Commands/
       ├── Queries/
       ├── Handlers/
       └── Validators/
   ```

2. **Command/Query Oluşturma**
   - IRequest<TResponse> interface'ini implement edin
   - Request ve Response DTO'larını tanımlayın

3. **Handler Oluşturma**
   - IRequestHandler<TRequest, TResponse> interface'ini implement edin
   - Business logic'i handler içinde yazın

4. **Validation Ekleme**
   - AbstractValidator<T> sınıfından türeyen validator oluşturun
   - Validation kurallarını tanımlayın

### Service Değiştirirken

1. **Interface First**
   - Önce interface'i güncelleyin
   - Sonra implementation'ı güncelleyin

2. **Backward Compatibility**
   - Mevcut method signature'larını değiştirmekten kaçının
   - Yeni overload'lar ekleyin

3. **Testing**
   - Unit test'leri güncelleyin
   - Integration test'leri çalıştırın

### Handler Değiştirirken

1. **Single Responsibility**
   - Her handler tek bir sorumluluğa sahip olmalı
   - Karmaşık logic'i domain service'lere taşıyın

2. **Error Handling**
   - Uygun exception'ları fırlatın
   - Try-catch blokları kullanın

3. **Performance**
   - Async/await pattern'ini kullanın
   - Database query'lerini optimize edin

## Testing Strategies

### Unit Testing
```csharp
[Test]
public async Task CreatePlayerHandler_ValidRequest_ShouldCreatePlayer()
{
    // Arrange
    var command = new CreatePlayerCommand
    {
        Name = "TestPlayer",
        UserId = Guid.NewGuid(),
        StartingLevel = 1
    };

    var mockRepository = new Mock<IPlayerRepository>();
    var mockMapper = new Mock<IMapper>();
    var mockValidator = new Mock<IValidator<CreatePlayerCommand>>();

    mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreatePlayerCommand>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(new ValidationResult());

    var handler = new CreatePlayerHandler(mockRepository.Object, mockMapper.Object, mockValidator.Object);

    // Act
    var result = await handler.Handle(command, CancellationToken.None);

    // Assert
    Assert.IsNotNull(result);
    mockRepository.Verify(r => r.AddAsync(It.IsAny<Player>()), Times.Once);
}
```

### Integration Testing
```csharp
[Test]
public async Task PlayerService_CreatePlayer_ShouldReturnPlayerDto()
{
    // Arrange
    using var scope = _serviceProvider.CreateScope();
    var playerService = scope.ServiceProvider.GetRequiredService<IPlayerService>();

    var request = new CreatePlayerRequest
    {
        Name = "IntegrationTestPlayer",
        UserId = Guid.NewGuid()
    };

    // Act
    var result = await playerService.CreatePlayerAsync(request);

    // Assert
    Assert.IsNotNull(result);
    Assert.AreEqual(request.Name, result.Name);
}
```

## Performance Considerations

1. **Async/Await Usage**
   - Tüm I/O operations'ları async yapın
   - ConfigureAwait(false) kullanın

2. **Memory Management**
   - IDisposable pattern'ini kullanın
   - Large object'leri pool'layın

3. **Caching**
   - Frequently accessed data'yı cache'leyin
   - Cache invalidation strategy'si belirleyin

4. **Database Optimization**
   - N+1 query problem'ini önleyin
   - Projection kullanın

## Best Practices

1. **CQRS Pattern**
   - Command'lar state değiştirmeli
   - Query'ler sadece data döndürmeli
   - Handler'lar single responsibility'ye uymalı

2. **Validation**
   - Input validation application layer'da yapılmalı
   - Business rule validation domain layer'da yapılmalı

3. **Error Handling**
   - Specific exception'lar kullanın
   - Error message'ları user-friendly olmalı

4. **Dependency Management**
   - Interface'leri application layer'da tanımlayın
   - Implementation'ları infrastructure layer'da yapın
