// GameServer/Program.cs

using BarbarosKs.GameServer;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.Handlers;
using BarbarosKs.GameServer.World;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

// Servisleri kaydet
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