using System.Text;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Infrastructure.Services;
using BarbarosKs.WebAPI.Managers;
using BarbarosKs.WebAPI.Security;
using BarbarosKs.WebAPI.World;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add Redis configuration
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
});

// Add Redis connection multiplexer (with fallback for development)
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    try 
    {
        return ConnectionMultiplexer.Connect(configuration + ",abortConnect=false");
    }
    catch (Exception ex)
    {
        var logger = sp.GetService<ILogger<Program>>();
        logger?.LogWarning("Redis connection failed: {Error}. Using in-memory cache as fallback.", ex.Message);
        
        // Fallback: Redis bağlantısı yapılamazsa null döndür
        // PlayerStatsService'de buna göre fallback davranış sergileyebiliriz
        throw new InvalidOperationException("Redis sunucusu çalışmıyor. Lütfen Redis'i başlatın veya geliştirme modunda çalışın.");
    }
});

// Register PlayerStatsService
// builder.Services.AddScoped<IPlayerStatsService, PlayerStatsService>();

// Add services to the container.
builder.Services.AddControllers();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Barbaros Korsan Simulator API", Version = "v1" });

    // JWT için Swagger yapılandırması
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            []
        }
    });
});

// JWT kimlik doğrulama yapılandırması
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey =
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? string.Empty))
    };
});

builder.Services.AddSingleton<IAuthorizationHandler, ServerSecretAuthHandler>();
builder.Services.AddAuthorization(options =>
{
    // "IsServer" adında yeni bir politika oluşturuyoruz.
    // Bu politika, ServerSecretRequirement'ı ve dolayısıyla ServerSecretAuthHandler'ı kullanır.
    options.AddPolicy("IsServer", policy => policy.Requirements.Add(new ServerSecretRequirement()));
});

// CORS yapılandırması
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// Veritabanı bağlantısı
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseNpgsql(connectionString));

// Servis kayıtları - Bu kısım app.Build() öncesinde olmalı!
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPlayerService, PlayerService>();
builder.Services.AddScoped<IPlayerStatsService, PlayerStatsService>();
builder.Services.AddScoped<ICannonballService, CannonballService>();
builder.Services.AddScoped<ICrewService, CrewService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IItemService, ItemService>();

// Redis Infrastructure
builder.Services.AddSingleton<BarbarosKs.WebAPI.Redis.RedisManager>();

// Manager'ları kaydet
builder.Services.AddSingleton<GameWorld>();
builder.Services.AddSingleton<ShipStatsManager>();
builder.Services.AddSingleton<CombatManager>();
builder.Services.AddSingleton<AmmoManager>();
builder.Services.AddSingleton<AOIManager>();
builder.Services.AddSingleton<GameStateManager>();
builder.Services.AddSingleton<AbilityManager>();
builder.Services.AddSingleton<ActiveCannonballManager>();

// App'i build et - Bu satırdan sonra servisleri ekleyemezsiniz!
var app = builder.Build();

// Manager'ları birbirlerine inject et
using (var scope = app.Services.CreateScope())
{
    var gameWorld = scope.ServiceProvider.GetRequiredService<GameWorld>();
    var shipStatsManager = scope.ServiceProvider.GetRequiredService<ShipStatsManager>();
    var combatManager = scope.ServiceProvider.GetRequiredService<CombatManager>();
    var ammoManager = scope.ServiceProvider.GetRequiredService<AmmoManager>();
    var aoiManager = scope.ServiceProvider.GetRequiredService<AOIManager>();
    var gameStateManager = scope.ServiceProvider.GetRequiredService<GameStateManager>();
    var abilityManager = scope.ServiceProvider.GetRequiredService<AbilityManager>();

    // Cross-manager injections
    gameWorld.InjectManagers(shipStatsManager, gameStateManager, combatManager, aoiManager, ammoManager, abilityManager);
    combatManager.InjectManagers(ammoManager);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Database seeding
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    // Apply migrations
    await context.Database.MigrateAsync();
    
    // Cache cannonball types to Redis (API başlangıcında)
    try
    {
        var ammoManager = scope.ServiceProvider.GetRequiredService<AmmoManager>();
        await ammoManager.CacheAllCannonballTypesAsync();
        logger.LogInformation("✅ Cannonball types cached to Redis successfully");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ Failed to cache cannonball types to Redis");
    }
    
    // Seed servers for connection management
    await ServerSeeder.SeedAsync(context, logger);
    
    // Seed cannonball types
    // await CannonballSeeder.SeedCannonballTypesAsync(context, logger);
    // await RoleSeeder.SeedRolesAsync(context, logger);
    //
    // // Seed all game items
    // await ItemSeeder.SeedItemsAsync(context);
    //
    // // Seed all crafting recipes
    // await RecipeSeeder.SeedRecipesAsync(context);
    //
    // // Seed crew types
    // await CrewSeeder.SeedCrewTypesAsync(context);
}

app.Run();