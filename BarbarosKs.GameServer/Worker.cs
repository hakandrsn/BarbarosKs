using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.Handlers;
using BarbarosKs.GameServer.Managers;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer
{
    /// <summary>
    /// GameServer'ın ana çalışma döngüsünü yöneten BackgroundService.
    /// MMO manager'ları ile entegre edilmiş
    /// </summary>
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly GameConnectionHandler _connectionHandler;
        private readonly GameWorld _gameWorld;
        private readonly Timer _gameLoopTimer;
        private readonly IServiceProvider _serviceProvider;

        public Worker(ILogger<Worker> logger, GameConnectionHandler connectionHandler, GameWorld gameWorld, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _connectionHandler = connectionHandler;
            _gameWorld = gameWorld;
            _serviceProvider = serviceProvider;
            _gameLoopTimer = new Timer(GameLoop, null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Servis başladığında çalışır.
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🚀 Game Worker starting at: {time}", DateTimeOffset.Now);

            // Manager'ları inject et (circular dependency'yi önlemek için)
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var statsManager = scope.ServiceProvider.GetRequiredService<ShipStatsManager>();
                var stateManager = scope.ServiceProvider.GetRequiredService<GameStateManager>();
                var combatManager = scope.ServiceProvider.GetRequiredService<CombatManager>();
                var aoiManager = scope.ServiceProvider.GetRequiredService<AOIManager>();
                var ammoManager = scope.ServiceProvider.GetRequiredService<AmmoManager>();
                var abilityManager = scope.ServiceProvider.GetRequiredService<AbilityManager>();
                
                _gameWorld.InjectManagers(statsManager, stateManager, combatManager, aoiManager, ammoManager, abilityManager);
                
                _logger.LogInformation("✅ All MMO Managers injected successfully");
                _logger.LogInformation("📊 Stats Manager: Real-time ship stats with Redis caching");
                _logger.LogInformation("🌍 State Manager: Global state synchronization");
                _logger.LogInformation("⚔️ Combat Manager: Advanced combat system with ammo integration");
                _logger.LogInformation("👁️ AOI Manager: 200m radius optimization for performance");
                _logger.LogInformation("🎯 Ammo Manager: Space attack ammunition system");
                _logger.LogInformation("✨ Ability Manager: Skills and abilities foundation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to inject MMO managers");
                throw;
            }

            // Oyun döngüsünü başlat (16ms = ~62.5 FPS)
            _gameLoopTimer.Change(TimeSpan.Zero, TimeSpan.FromMilliseconds(16));

            _logger.LogInformation("🎮 Game loop started at 62.5 FPS");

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