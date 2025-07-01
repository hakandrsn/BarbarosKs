using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.Core;
using BarbarosKs.GameServer.World;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using StackExchange.Redis;

namespace BarbarosKs.GameServer.Handlers
{
    /// <summary>
    /// TCP istemci bağlantılarını kabul eden, yöneten ve gelen mesajları işleyen ana ağ sınıfı.
    /// </summary>
    public class GameConnectionHandler(
        ILogger<GameConnectionHandler> logger,
        GameWorld gameWorld,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory,
        IConnectionMultiplexer redis)
        : IGameMessageHandler
    {
        // Scoped servisleri (DbContext, TokenService) kullanmak için
        private readonly IDatabase _redisDb = redis.GetDatabase();

        private readonly ConcurrentDictionary<string, GameClient> _clients = new();
        private TcpListener? _tcpListener;
        private readonly int _port = configuration.GetValue("GameServer:Port", 9999);
        private bool _isRunning;

        #region Bağlantı Yönetimi

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _tcpListener = new TcpListener(IPAddress.Any, _port);
            _tcpListener.Start();
            _isRunning = true;
            logger.LogInformation("GameConnectionHandler started on port {Port}", _port);

            while (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var tcpClient = await _tcpListener.AcceptTcpClientAsync(cancellationToken);
                    var clientId = Guid.NewGuid().ToString(); // Geçici bağlantı ID'si
                    var gameClient = new GameClient(clientId, tcpClient, this);

                    if (!_clients.TryAdd(clientId, gameClient)) continue;
                    logger.LogInformation("Client connected with temporary ID: {ClientId}", clientId);
                    _ = Task.Run(() => HandleClientConnection(gameClient), cancellationToken);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { logger.LogError(ex, "Error accepting client connection."); }
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _tcpListener?.Stop();
            foreach (var client in _clients.Values.ToList())
            {
                DisconnectClient(client.Id);
            }
        }

        private async Task HandleClientConnection(GameClient client)
        {
            try
            {
                await client.StartReceiving();
            }
            finally
            {
                DisconnectClient(client.Id);
            }
        }

        public void DisconnectClient(string clientId)
        {
            if (!_clients.TryRemove(clientId, out var client)) return;

            client.Disconnect();

            if (!client.PlayerId.HasValue) return;
            var removedShipIds = gameWorld.RemoveShipsByPlayer(client.PlayerId.Value);
            logger.LogInformation("Player disconnected and removed from world: PlayerId={PlayerId}", client.PlayerId);

            foreach (var despawnMessage in removedShipIds.Select(shipId => new GameMessage {
                         Type = MessageType.S2C_EntityDespawn,
                         DataJson = JsonConvert.SerializeObject(new S2C_EntityDespawnData { EntityId = shipId.ToString(), Reason = "Disconnected" })
                     }))
            {
                _ = BroadcastMessageAsync(despawnMessage, clientId);
            }
        }

        #endregion

        #region Mesaj İşleme

        public async Task HandleClientMessage(string clientId, string message)
        {
            try
            {
                var gameMessage = JsonConvert.DeserializeObject<GameMessage>(message);
                if (gameMessage == null) 
                {
                    logger.LogWarning("Failed to deserialize message from client {ClientId}", clientId);
                    return;
                }
                
                // Sadece önemli mesajları logla (Transform ve Ping hariç)
                if (gameMessage.Type != MessageType.C2S_TransformUpdate && gameMessage.Type != MessageType.C2S_Ping)
                {
                    logger.LogInformation("Message received: {MessageType} from client {ClientId}", gameMessage.Type, clientId);
                }
                
                if (!_clients.TryGetValue(clientId, out var client)) 
                {
                    logger.LogWarning("Client {ClientId} not found in clients dictionary", clientId);
                    return;
                }
                
                if (!client.IsAuthenticated && gameMessage.Type != MessageType.C2S_JoinGame)
                {
                    logger.LogWarning("Unauthenticated client {ClientId} tried to send {MessageType}. Disconnecting.", clientId, gameMessage.Type);
                    DisconnectClient(clientId);
                    return;
                }

                await ProcessGameMessageAsync(client, gameMessage);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deserializing message from client {ClientId}. Message: {Message}", clientId, message);
            }
        }

        private async Task ProcessGameMessageAsync(GameClient client, GameMessage message)
        {
            switch (message.Type)
            {
                case MessageType.C2S_JoinGame:
                    await HandleJoinGameAsync(client, message);
                    break;
                case MessageType.C2S_TransformUpdate:
                    await HandleTransformUpdateAsync(client, message);
                    break;
                case MessageType.C2S_PlayerAction:
                    await HandlePlayerActionAsync(client, message);
                    break;
                case MessageType.C2S_Ping:
                    await HandlePingAsync(client, message);
                    break;
                case MessageType.S2C_WorldState:
                case MessageType.S2C_EntitySpawn:
                case MessageType.S2C_EntityDespawn:
                case MessageType.S2C_TransformUpdate:
                case MessageType.S2C_HealthUpdate:
                case MessageType.S2C_ActionAcknowledged:
                case MessageType.S2C_ActionFailed:
                case MessageType.S2C_Pong:
                    // Server-to-Client mesajları burada işlenmez
                    break;
                default:
                    logger.LogWarning("Unknown message type received: {MessageType}", message.Type);
                    break;
            }
        }

        private async Task HandleJoinGameAsync(GameClient client, GameMessage message)
        {
            logger.LogInformation("🟡 [JOIN REQUEST] Join request received from client {ClientId}", client.Id);
            logger.LogInformation("🔍 [JOIN REQUEST] Message DataJson: {DataJson}", message.DataJson);
            
            // Scoped servisleri (DbContext, TokenService) güvenli bir şekilde kullanmak için yeni bir scope oluşturuyoruz.
            using var scope = scopeFactory.CreateScope();
            var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
            var dbContext = scope.ServiceProvider.GetRequiredService<GameDbContext>();

            var joinData = JsonConvert.DeserializeObject<C2S_JoinGameData>(message.DataJson);
            if (joinData == null) 
            { 
                logger.LogError("❌ [JOIN REQUEST] Join data deserialization failed for client {ClientId}", client.Id);
                DisconnectClient(client.Id); 
                return; 
            }

            logger.LogInformation("✅ [JOIN REQUEST] Join data received. ShipId: {ShipId}, Token length: {TokenLength}", 
                joinData.SelectedShipId, joinData.AuthToken?.Length ?? 0);

            // İstemciden gelen token'ı doğrula ve içinden Account ID'yi al.
            logger.LogInformation("🔍 [TOKEN VALIDATION] Validating JWT token...");
            var accountId = tokenService.ValidateJwtToken(joinData.AuthToken);
            if (accountId == null)
            {
                logger.LogWarning("❌ [TOKEN VALIDATION] Invalid join token from client {ClientId}. Token: {Token}", 
                    client.Id, joinData.AuthToken?.Substring(0, Math.Min(50, joinData.AuthToken?.Length ?? 0)));
                DisconnectClient(client.Id);
                return;
            }

            logger.LogInformation("✅ [TOKEN VALIDATION] Token validation successful. AccountId: {AccountId}", accountId);

            // Veritabanından oyuncuyu ve seçtiği gemiyi çek
            logger.LogInformation("🔍 [DATABASE] Looking up player for AccountId: {AccountId}", accountId);
            var player = await dbContext.Players.FirstOrDefaultAsync(p => p.AccountId == accountId.Value);
            if (player == null)
            {
                logger.LogWarning("❌ [DATABASE] Player not found for AccountId: {AccountId}", accountId);
                DisconnectClient(client.Id);
                return;
            }

            logger.LogInformation("✅ [DATABASE] Player found. PlayerId: {PlayerId}", player.Id);
            
            logger.LogInformation("🔍 [DATABASE] Looking up ship. ShipId: {ShipId}, PlayerId: {PlayerId}", joinData.SelectedShipId, player.Id);
            var ship = await dbContext.Ships.Include(s => s.Player).FirstOrDefaultAsync(s => s.Id == joinData.SelectedShipId && s.PlayerId == player.Id);
            
            if (ship == null)
            {
                logger.LogWarning("❌ [DATABASE] Player {PlayerId} tried to join with a ship they don't own: {ShipId}",
                    player.Id, joinData.SelectedShipId);
                DisconnectClient(client.Id);
                return;
            }

            logger.LogInformation("✅ [DATABASE] Ship found and ownership verified. ShipId: {ShipId}", ship.Id);

            // Her şey yolunda, istemciyi "doğrulanmış" olarak işaretle ve ID'lerini ata.
            client.IsAuthenticated = true;
            client.PlayerId = player?.Id;
            client.ActiveShipId = ship.Id;
            
            logger.LogInformation("🔍 [WORLD] Adding ship to game world...");
            // Gemiyi oyun dünyasına ekle
            gameWorld.AddShipToWorld(ship);
            if (player != null)
            {
                logger.LogInformation("✅ [WORLD] Player authenticated and ship added to world. PlayerId: {PlayerId}, ShipId: {ShipId}", player.Id, ship.Id);

                // 1. Yeni bağlanan oyuncuya mevcut dünya durumunu gönder
                logger.LogInformation("🔍 [WORLD STATE] Getting world state...");
                var worldStateData = gameWorld.GetWorldState(player.Id, ship.Id);
                logger.LogInformation("✅ [WORLD STATE] World state obtained. Entity count: {EntityCount}", worldStateData.Entities.Count);
                
                var worldStateMessage = new GameMessage
                    { Type = MessageType.S2C_WorldState, DataJson = JsonConvert.SerializeObject(worldStateData) };
                
                logger.LogInformation("🔍 [MESSAGE SEND] Sending world state to client {ClientId}...", client.Id);
                await SendMessageToClientAsync(client.Id, worldStateMessage);
                logger.LogInformation("✅ [MESSAGE SEND] World state sent to client {ClientId}. Entity count: {EntityCount}", 
                    client.Id, worldStateData.Entities.Count);

                // 2. Diğer oyunculara yeni geminin dünyaya katıldığını bildir
                logger.LogInformation("🔍 [BROADCAST] Broadcasting entity spawn to other players...");
                var spawnData = new S2C_EntitySpawnData
                    { Entity = worldStateData.Entities.First(e => e.EntityId == ship.Id.ToString()) };
                var spawnMessage = new GameMessage
                    { Type = MessageType.S2C_EntitySpawn, DataJson = JsonConvert.SerializeObject(spawnData) };
                await BroadcastMessageAsync(spawnMessage, client.Id);

                logger.LogInformation("✅ [BROADCAST] Entity spawn message broadcasted for ship {ShipId}", ship.Id);
                logger.LogInformation("🟢 [JOIN REQUEST] Join request completed successfully for client {ClientId}", client.Id);
            }
        }

        private async Task HandleTransformUpdateAsync(GameClient client, GameMessage message)
        {
            var transformData = JsonConvert.DeserializeObject<C2S_TransformUpdateData>(message.DataJson);
            if (transformData == null || !client.ActiveShipId.HasValue) return;

            // Oyuncunun gemisinin pozisyonunu oyun dünyasında güncelle
            gameWorld.UpdateShipTransform(client.ActiveShipId.Value, transformData.Position, transformData.Rotation, transformData.Velocity);
            
            logger.LogDebug("Transform update received from {ClientId} for ship {ShipId}", client.Id, client.ActiveShipId);
        }

        private async Task HandlePlayerActionAsync(GameClient client, GameMessage message)
        {
            var actionData = JsonConvert.DeserializeObject<C2S_PlayerActionData>(message.DataJson);
            if (actionData == null || !client.ActiveShipId.HasValue || !client.PlayerId.HasValue) return;

            logger.LogInformation("🎯 Player action received: {ActionType} from {ClientId}", actionData.ActionType, client.Id);
            
            // 🚀 YENİ: Redis'ten player stats'larını al
            using var scope = scopeFactory.CreateScope();
            var playerStatsService = scope.ServiceProvider.GetRequiredService<IPlayerStatsService>();
            
            try
            {
                var playerStats = await playerStatsService.GetCachedPlayerStats(client.PlayerId.Value, client.ActiveShipId.Value);
                
                if (playerStats == null)
                {
                    logger.LogWarning("⚠️ Player stats bulunamadı cache'de: PlayerId={PlayerId}, ShipId={ShipId}", 
                        client.PlayerId, client.ActiveShipId);
                    
                    // Stats cache'de yok, hesapla ve cache'le
                    playerStats = await playerStatsService.CalculateAndCachePlayerStats(client.PlayerId.Value, client.ActiveShipId.Value);
                }

                // Action tipine göre işle
                switch (actionData.ActionType.ToLower())
                {
                    case "primaryattack":
                    case "attack":
                        await HandleAttackAction(client, actionData, playerStats);
                        break;
                    
                    default:
                        logger.LogWarning("❌ Bilinmeyen action tipi: {ActionType}", actionData.ActionType);
                        var failMessage = new GameMessage
                        {
                            Type = MessageType.S2C_ActionFailed,
                            DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { Reason = "Bilinmeyen aksiyon tipi" })
                        };
                        await SendMessageToClientAsync(client.Id, failMessage);
                        break;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Player action işleme hatası: PlayerId={PlayerId}, ActionType={ActionType}", 
                    client.PlayerId, actionData.ActionType);
                
                var errorMessage = new GameMessage
                {
                    Type = MessageType.S2C_ActionFailed,
                    DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { Reason = "Sunucu hatası" })
                };
                await SendMessageToClientAsync(client.Id, errorMessage);
            }
        }

        /// <summary>
        /// Redis'ten alınan player stats'ları kullanarak attack action'ını işler
        /// </summary>
        private async Task HandleAttackAction(GameClient attacker, C2S_PlayerActionData actionData, PlayerCalculatedStatsDto attackerStats)
        {
            logger.LogInformation("⚔️ Attack action: PlayerId={PlayerId}, AttackRate={AttackRate}, AttackPower={AttackPower}", 
                attacker.PlayerId, attackerStats.AttackRate, attackerStats.AttackPower);

            // 1. Hedef var mı kontrol et
            if (string.IsNullOrEmpty(actionData.TargetEntityId))
            {
                logger.LogWarning("❌ [ATTACK RULE] Hedef seçilmedi");
                var noTargetMessage = new GameMessage
                {
                    Type = MessageType.S2C_ActionFailed,
                    DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { 
                        ActionType = actionData.ActionType,
                        Reason = "Hedef seçilmedi" 
                    })
                };
                await SendMessageToClientAsync(attacker.Id, noTargetMessage);
                return;
            }

            // 2. Saldıran gemi var mı kontrol et
            if (!attacker.ActiveShipId.HasValue)
            {
                logger.LogWarning("❌ [ATTACK RULE] Saldıran geminin aktif ship ID'si yok");
                var noShipMessage = new GameMessage
                {
                    Type = MessageType.S2C_ActionFailed,
                    DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { 
                        ActionType = actionData.ActionType,
                        Reason = "Aktif gemi bulunamadı" 
                    })
                };
                await SendMessageToClientAsync(attacker.Id, noShipMessage);
                return;
            }

            // 3. Saldıran gemi oyun dünyasında var mı kontrol et
            if (!gameWorld.TryGetShip(attacker.ActiveShipId.Value, out var attackerShip) || attackerShip == null)
            {
                logger.LogWarning("❌ [ATTACK RULE] Saldıran gemi oyun dünyasında bulunamadı");
                var noAttackerMessage = new GameMessage
                {
                    Type = MessageType.S2C_ActionFailed,
                    DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { 
                        ActionType = actionData.ActionType,
                        Reason = "Saldıran gemi bulunamadı" 
                    })
                };
                await SendMessageToClientAsync(attacker.Id, noAttackerMessage);
                return;
            }

            // 4. Menzil kontrolü - Hedef gemi pozisyonunu bul
            Ship? targetShip = null;
            
            logger.LogInformation("🔍 [TARGET SEARCH] Hedef aranıyor: {TargetEntityId}", actionData.TargetEntityId);
            
            // Önce EntityId ile bul (Player gemileri için)
            targetShip = gameWorld.GetShipByEntityId(actionData.TargetEntityId);
            if (targetShip != null)
            {
                logger.LogInformation("✅ [TARGET SEARCH] Hedef EntityId ile bulundu: {ShipName} (ID: {ShipId})", 
                    targetShip.Name, targetShip.Id);
            }
            else
            {
                logger.LogInformation("❌ [TARGET SEARCH] EntityId ile bulunamadı, name ile deneniyor...");
                
                // EntityId ile bulunamadıysa name ile bul (TestEnemy gibi statik objeler için)
                targetShip = gameWorld.GetShipByName(actionData.TargetEntityId);
                if (targetShip != null)
                {
                    logger.LogInformation("✅ [TARGET SEARCH] Hedef Name ile bulundu: {ShipName} (ID: {ShipId})", 
                        targetShip.Name, targetShip.Id);
                }
                else
                {
                    logger.LogWarning("❌ [TARGET SEARCH] Name ile de bulunamadı");
                }
            }
            
            // Hala bulunamadıysa hata ver
            if (targetShip == null)
            {
                logger.LogWarning("❌ [ATTACK RULE] Hedef gemi bulunamadı: {TargetId}", actionData.TargetEntityId);
                var noTargetShipMessage = new GameMessage
                {
                    Type = MessageType.S2C_ActionFailed,
                    DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { 
                        ActionType = actionData.ActionType,
                        Reason = $"Hedef gemi bulunamadı: {actionData.TargetEntityId}" 
                    })
                };
                await SendMessageToClientAsync(attacker.Id, noTargetShipMessage);
                return;
            }
            
            // Menzil kontrolü (gerçek hedef pozisyonu ile)
            const float MAX_ATTACK_RANGE = 100f; // GameSettings'den gelecek ileride
            var distance = Vector3.Distance(attackerShip.Position, targetShip.Position);
            
            if (distance > MAX_ATTACK_RANGE)
            {
                logger.LogWarning("❌ [ATTACK RULE] Hedef menzil dışında: {Distance}m > {MaxRange}m", distance, MAX_ATTACK_RANGE);
                var rangeMessage = new GameMessage
                {
                    Type = MessageType.S2C_ActionFailed,
                    DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { 
                        ActionType = actionData.ActionType,
                        Reason = $"Hedef menzil dışında ({distance:F1}m > {MAX_ATTACK_RANGE}m)" 
                    })
                };
                await SendMessageToClientAsync(attacker.Id, rangeMessage);
                return;
            }
            
            logger.LogInformation("✅ [ATTACK RULE] Hedef bulundu ve menzilde: {TargetName} - Mesafe: {Distance}m", 
                targetShip.Name, distance);

            // 5. Attack Rate (Cooldown) kontrolü - Redis'te son saldırı zamanını kaydet
            var lastAttackKey = $"player:{attacker.PlayerId}:last_attack";
            
            // ✅ Redis'ten son saldırı zamanını kontrol et
            var lastAttackTimeString = await _redisDb.StringGetAsync(lastAttackKey);
            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            
            if (lastAttackTimeString.HasValue && long.TryParse(lastAttackTimeString, out var lastAttackTime))
            {
                var timeSinceLastAttack = currentTime - lastAttackTime;
                if (timeSinceLastAttack < attackerStats.AttackRate)
                {
                    var remainingCooldown = attackerStats.AttackRate - timeSinceLastAttack;
                    logger.LogWarning("❌ [ATTACK RULE] Saldırı cooldown'da: {Remaining}s kaldı", remainingCooldown);
                    
                    var cooldownMessage = new GameMessage
                    {
                        Type = MessageType.S2C_ActionFailed,
                        DataJson = JsonConvert.SerializeObject(new S2C_ActionFailedData { 
                            ActionType = actionData.ActionType,
                            Reason = $"Saldırı cooldown'da ({remainingCooldown:F1}s kaldı)" 
                        })
                    };
                    await SendMessageToClientAsync(attacker.Id, cooldownMessage);
                    return;
                }
            }

            // ✅ Tüm kurallar geçildi - Saldırı işle
            logger.LogInformation("✅ [ATTACK RULE] Tüm saldırı kuralları geçildi");

            // Attack Rate'e göre cooldown hesapla (saniye cinsinden ateş aralığı)
            var attackCooldown = attackerStats.AttackRate; // Örn: AttackRate = 15 → 15 saniyede bir ateş, AttackRate = 2 → 2 saniyede bir ateş
            var damage = (int)(attackerStats.AttackPower * attackerStats.CannonPower); // Hesaplanmış hasar
            
            logger.LogInformation("✅ Saldırı başarılı: Damage={Damage}, Cooldown={Cooldown}s, AttackRate={AttackRate}", 
                damage, attackCooldown, attackerStats.AttackRate);

            // ✅ Son saldırı zamanını Redis'e kaydet
            await _redisDb.StringSetAsync(lastAttackKey, currentTime, TimeSpan.FromHours(1)); // 1 saat expire time

            // ✅ Tüm kurallar geçti - Ateş etme onayı ver!
            logger.LogInformation("🎯 [ATTACK SUCCESS] Oyuncu {PlayerId} ateş edebilir! Hedef: {TargetId}, Damage: {Damage}, Cooldown: {AttackRate}s", 
                attacker.PlayerId, actionData.TargetEntityId, damage, attackCooldown);
            
            // ✅ İlk olarak ateş eden oyuncuya onay mesajı gönder
            var successMessage = new GameMessage
            {
                Type = MessageType.S2C_ActionAcknowledged,
                DataJson = JsonConvert.SerializeObject(new 
                {
                    ActionType = actionData.ActionType,
                    Success = true,
                    Damage = damage,
                    AttackRate = attackCooldown,
                    Cooldown = attackCooldown,
                    TargetId = actionData.TargetEntityId,
                    TargetName = targetShip.Name,
                    Distance = distance,
                    Message = "Ateş etme onaylandı!"
                })
            };
            
            await SendMessageToClientAsync(attacker.Id, successMessage);
            
            // ✅ Tüm oyunculara gülle spawn mesajı gönder (görsel efekt için)
            var projectileId = Guid.NewGuid().ToString();
            var flightTime = distance / 25f; // 25 m/s hız varsayılan (GameSettings'den gelecek)
            
            var projectileMessage = new GameMessage
            {
                Type = MessageType.S2C_ProjectileSpawn,
                DataJson = JsonConvert.SerializeObject(new S2C_ProjectileSpawnData
                {
                    ProjectileId = projectileId,
                    ProjectileType = "Cannonball", // WeaponSystem'den gelecek
                    ShooterId = attacker.Id,
                    TargetId = actionData.TargetEntityId,
                    StartPosition = attackerShip.Position,
                    TargetPosition = targetShip.Position,
                    Damage = damage,
                    FlightTime = flightTime
                })
            };
            
            // Tüm oyunculara broadcast et
            await BroadcastMessageAsync(projectileMessage);
            logger.LogInformation("🚀 [PROJECTILE] Gülle spawn mesajı tüm oyunculara gönderildi: {ProjectileId}", projectileId);
        }

        private async Task HandlePingAsync(GameClient client, GameMessage message)
        {
            var timestamp = JsonConvert.DeserializeObject<long>(message.DataJson);
            
            // Pong yanıtı gönder
            var pongMessage = new GameMessage
            {
                Type = MessageType.S2C_Pong,
                DataJson = JsonConvert.SerializeObject(timestamp)
            };
            await SendMessageToClientAsync(client.Id, pongMessage);
            
            logger.LogDebug("Ping-Pong with client {ClientId}", client.Id);
        }

        #endregion

        #region Mesaj Yayınlama
        
        public async Task BroadcastMessageAsync(GameMessage message, string? excludeClientId = null)
        {
            var json = JsonConvert.SerializeObject(message);
            var tasks = _clients.Values
                .Where(c => c.Id != excludeClientId && c.IsAuthenticated)
                .Select(c => c.SendMessage(json));
            await Task.WhenAll(tasks);
        }

        public async Task SendMessageToClientAsync(string clientId, GameMessage message)
        {
            logger.LogDebug("🔍 [SEND MESSAGE] Attempting to send message to client {ClientId}. MessageType: {MessageType}", clientId, message.Type);
            
            if (_clients.TryGetValue(clientId, out var client))
            {
                logger.LogDebug("✅ [SEND MESSAGE] Client found. Sending message...");
                var json = JsonConvert.SerializeObject(message);
                logger.LogDebug("🔍 [SEND MESSAGE] Message JSON length: {Length} characters", json.Length);
                
                try
                {
                    await client.SendMessage(json);
                    logger.LogDebug("✅ [SEND MESSAGE] Message sent successfully to client {ClientId}", clientId);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "❌ [SEND MESSAGE] Failed to send message to client {ClientId}", clientId);
                }
            }
            else
            {
                logger.LogWarning("❌ [SEND MESSAGE] Client {ClientId} not found in clients dictionary", clientId);
            }
        }

        #endregion
    }
}