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

var builder = Host.CreateApplicationBuilder(args);

// Veritabanı bağlantısı
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseNpgsql(connectionString));

// Servis kayıtları
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPlayerService, PlayerService>();

// GameServer servisleri
builder.Services.AddSingleton<GameWorld>();
builder.Services.AddSingleton<GameConnectionHandler>();
builder.Services.AddHostedService<Worker>();

// Configuration ekle
builder.Services.AddSingleton<IConfiguration>(builder.Configuration);

var host = builder.Build();

try
{
    await host.RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"Host terminated unexpectedly: {ex.Message}");
}