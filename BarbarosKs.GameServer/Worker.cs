using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.Handlers;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer
{
    /// <summary>
    /// GameServer'ın ana çalışma döngüsünü yöneten BackgroundService.
    /// </summary>
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly GameConnectionHandler _connectionHandler;
        private readonly GameWorld _gameWorld;
        private readonly Timer _gameLoopTimer;

        // IConfiguration'ı artık doğrudan kullanmıyoruz, onu Handler'a devrettik.
        public Worker(ILogger<Worker> logger, GameConnectionHandler connectionHandler, GameWorld gameWorld)
        {
            _logger = logger;
            _connectionHandler = connectionHandler;
            _gameWorld = gameWorld;
            _gameLoopTimer = new Timer(GameLoop, null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Servis başladığında çalışır.
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Game Worker starting at: {time}", DateTimeOffset.Now);

            // Oyun döngüsünü başlat (16ms = ~62.5 FPS)
            _gameLoopTimer.Change(TimeSpan.Zero, TimeSpan.FromMilliseconds(16));

            // Ağ dinleyicisini, bu servis durdurulana kadar çalışacak şekilde başlat
            await _connectionHandler.StartAsync(stoppingToken);
        }
        
        /// <summary>
        /// Her 16 milisaniyede bir çalışan ana oyun döngüsü metodu.
        /// </summary>
        private void GameLoop(object? state)
        {
            try
            {
                // 1. Oyun dünyasındaki varlıkların mantığını güncelle (örn: NPC AI)
                _gameWorld.Update();

                // 2. Dünyadaki tüm varlıkların güncel pozisyonlarını tüm istemcilere yayınla
                BroadcastTransformUpdates();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in game loop.");
            }
        }

        /// <summary>
        /// Dünyadaki pozisyonu değişen gemilerin pozisyonlarını tek bir paket halinde tüm oyunculara gönderir.
        /// OPTIMIZASYON: Sadece hareket eden gemilerin verilerini gönderir.
        /// </summary>
        private void BroadcastTransformUpdates()
        {
            // Sadece pozisyonu değişen gemileri al
            var changedShips = _gameWorld.GetShipsWithChangedPositions();
            if (changedShips.Count == 0) 
            {
                // Hiçbir gemi hareket etmemiş, gereksiz broadcast yapma
                return;
            }

            // Değişen gemilerin transform verilerini hazırla
            var transformData = new S2C_TransformUpdateData
            {
                Transforms = changedShips.ToDictionary(
                    ship => ship.Id.ToString(),
                    ship => new S2C_TransformUpdateData.TransformData
                    {
                        Position = ship.Position,
                        Rotation = ship.Rotation
                    })
            };

            var message = new GameMessage
            {
                Type = MessageType.S2C_TransformUpdate,
                DataJson = JsonConvert.SerializeObject(transformData)
            };

            // Son broadcast edilen pozisyonları güncelle
            _gameWorld.UpdateLastBroadcastPositions(changedShips);

            // Bu mesajı tüm bağlı ve kimliği doğrulanmış istemcilere gönder
            _ = _connectionHandler.BroadcastMessageAsync(message);

            _logger.LogDebug("📡 [BROADCAST] {ChangedShipCount} gemi pozisyon güncellendi", changedShips.Count);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Game Worker stopping.");
            _gameLoopTimer?.Change(Timeout.Infinite, 0);
            _connectionHandler.Stop();
            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _gameLoopTimer?.Dispose();
            base.Dispose();
        }
    }
}