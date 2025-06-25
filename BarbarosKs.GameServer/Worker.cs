// GameServer/Worker.cs

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using BarbarosKs.GameServer.Handlers;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.World;

namespace BarbarosKs.GameServer;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly GameConnectionHandler _connectionHandler;
    private readonly GameWorld _gameWorld;
    private readonly Timer _gameUpdateTimer;

    public Worker(ILogger<Worker> logger, GameConnectionHandler connectionHandler, GameWorld gameWorld,
        IConfiguration configuration)
    {
        _logger = logger;
        _connectionHandler = connectionHandler;
        _gameWorld = gameWorld;

        // Oyun döngüsü timer'ı (60 FPS = 16ms)
        _gameUpdateTimer = new Timer(GameUpdate, null, Timeout.Infinite, Timeout.Infinite);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Game server worker starting...");

        // Oyun döngüsünü başlat
        _gameUpdateTimer.Change(0, 16);

        // Connection handler'ı başlat
        await _connectionHandler.StartAsync(stoppingToken);
    }

    private void GameUpdate(object? state)
    {
        try
        {
            _gameWorld.Update();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in game update loop");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Game server worker stopping...");

        _gameUpdateTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        _connectionHandler.Stop();

        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _gameUpdateTimer?.Dispose();
        base.Dispose();
    }
}