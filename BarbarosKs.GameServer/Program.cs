// GameServer/Program.cs

using BarbarosKs.Application.Interfaces;
using BarbarosKs.GameServer;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Handlers;
using BarbarosKs.GameServer.World;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

Console.WriteLine("🚀 BarbarosKs GameServer başlatılıyor...");

var builder = Host.CreateApplicationBuilder(args);

// Console logging'i etkinleştir
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Debug);

Console.WriteLine("✅ Logging konfigürasyonu tamamlandı");

// Veritabanı bağlantısı
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
Console.WriteLine($"🔍 Database bağlantısı: {connectionString}");

builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseNpgsql(connectionString));

Console.WriteLine("✅ Database context eklendi");

// Redis configuration
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    return ConnectionMultiplexer.Connect(configuration);
});

// Servis kayıtları
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPlayerService, PlayerService>();
builder.Services.AddScoped<IPlayerStatsService, PlayerStatsService>();

Console.WriteLine("✅ Application servisleri eklendi");

// GameServer servisleri
builder.Services.AddSingleton<GameWorld>();
builder.Services.AddSingleton<GameConnectionHandler>();
builder.Services.AddHostedService<Worker>();

Console.WriteLine("✅ GameServer servisleri eklendi");

// Configuration ekle
builder.Services.AddSingleton<IConfiguration>(builder.Configuration);

var host = builder.Build();

Console.WriteLine("🔍 Host build edildi, servisler başlatılıyor...");

// Database migration check (optional)
try
{
    using var scope = host.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<GameDbContext>();
    Console.WriteLine("🔍 Database bağlantısı test ediliyor...");
    await dbContext.Database.CanConnectAsync();
    Console.WriteLine("✅ Database bağlantısı başarılı!");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Database bağlantı hatası: {ex.Message}");
    Console.WriteLine("⚠️ Server devam ediyor ama database sorunu var...");
}

Console.WriteLine("🟢 GameServer tamamen başlatıldı ve bağlantıları dinliyor!");
Console.WriteLine("📡 Port: 9999");
Console.WriteLine("🛑 Durdurmak için Ctrl+C");
Console.WriteLine("═══════════════════════════════════");

try
{
    await host.RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Host terminated unexpectedly: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}