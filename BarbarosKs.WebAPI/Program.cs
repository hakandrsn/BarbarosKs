using System.Text;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Infrastructure.Services;
using BarbarosKs.Shared;
using BarbarosKs.WebAPI.Managers;
using BarbarosKs.WebAPI.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;
using Serilog;
using OpenTelemetry.Metrics;

// --- 1. Başlatma ve Loglama ---
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

Log.Information("Starting web host...");

// Claim mapping temizliği (uid, sub gibi alanların ismini korumak için)
System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

// --- 2. Konfigürasyonlar ---
builder.Configuration.AddJsonFile("Constants/Default.json", optional: false, reloadOnChange: true);
builder.Services.Configure<GameSettings>(builder.Configuration);

// Serilog Entegrasyonu
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// OpenTelemetry Metrikleri
builder.Services.AddOpenTelemetry()
    .WithMetrics(meterProviderBuilder =>
    {
        meterProviderBuilder
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddMeter("BarbarosKs.WebAPI.Metrics")
            .AddPrometheusExporter();
    });

// --- 3. Veritabanı ve Redis ---
// PostgreSQL Bağlantısı
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseNpgsql(connectionString));

// Redis Cache (IDistributedCache)
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
});

// Redis ConnectionMultiplexer (Custom kullanımlar için)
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
        logger?.LogWarning("Redis connection failed: {Error}. Using in-memory cache as fallback if possible.",
            ex.Message);

        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("CRITICAL: Redis sunucusu çalışmıyor ve Production ortamındasınız.");
        }

        throw; // Development ortamında da Redis'in çalıştığından emin olmak için hatayı fırlatıyoruz.
    }
});

// Memory Cache (Auth Rate Limiting vb. için)
builder.Services.AddMemoryCache();

// --- 4. Servisler ve Bağımlılıklar (DI) ---
builder.Services.AddControllers();

// Factory'ler
builder.Services.AddScoped<BarbarosKs.Infrastructure.Factories.ShipFactory>();

// Temel Servisler (Scoped: Her istek için yeniden oluşturulur)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPlayerService, PlayerService>();
builder.Services.AddScoped<IPlayerStatsService, PlayerStatsService>();
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();

// Eski Servisler
builder.Services.AddScoped<ICrewService, CrewService>();
builder.Services.AddScoped<ISyncService, SyncService>();

// --- Manager'lar (ÖNEMLİ DÜZELTME) ---
// Veritabanı kullanan manager'lar SCOPED olmalı, yoksa hata alırsın.
builder.Services.AddScoped<SpawnManager>();
builder.Services.AddScoped<CombatManager>();
builder.Services.AddScoped<AmmoManager>();

// Sadece hafızada (RAM) tüm oyuncular için ortak veri tutanlar SINGLETON olabilir
builder.Services.AddSingleton<BarbarosKs.WebAPI.Redis.RedisManager>();
builder.Services.AddSingleton<WorldStateManager>();
builder.Services.AddSingleton<ActiveCannonballManager>();
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddSingleton<AbilityManager>();

// --- 5. Swagger / OpenAPI ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Barbaros Korsan Simulator API", Version = "v1" });

    // GÜNCELLENMİŞ JWT AYARI: Artık "Bearer " yazmana gerek yok, sadece token yapıştır.
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http, // Http olarak değiştirdik
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Token'ınızı doğrudan buraya yapıştırın. (Bearer öneki otomatik eklenir)"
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
            Array.Empty<string>()
        }
    });
});

// --- 6. Auth & Güvenlik ---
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

builder.Services.AddSingleton<IAuthorizationHandler, ServerApiKeyAuthHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("IsServer", policy => policy.Requirements.Add(new ServerApiKeyRequirement()));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => { policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader(); });
});

// --- 7. Uygulamayı Derleme ve Çalıştırma ---
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapPrometheusScrapingEndpoint();
app.UseCors("AllowAll");
app.UseSerilogRequestLogging();

app.UseAuthentication(); // Önce kimlik
app.UseAuthorization(); // Sonra yetki

app.MapControllers();

try
{
    Log.Information("Application Starting Up...");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "The application failed to start correctly.");
}
finally
{
    Log.CloseAndFlush();
}