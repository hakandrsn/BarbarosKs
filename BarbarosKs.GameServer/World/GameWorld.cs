using System.Collections.Concurrent;
using System.Numerics;
using BarbarosKs.Domain.Entities; // Domain entity'lerini kullanmak için
using BarbarosKs.Shared.DTOs; // Gerçek zamanlı oyun DTO'larını kullanmak için

namespace BarbarosKs.GameServer.World
{
    /// <summary>
    /// Oyun dünyasındaki tüm aktif varlıkları (gemiler, NPC'ler) yönetir,
    /// oyun döngüsünü çalıştırır ve aksiyonları işler.
    /// </summary>
    public class GameWorld
    {
        private readonly ILogger<GameWorld> _logger;

        // Artık dünyadaki aktif gemileri Ship.Id'leri ile saklıyoruz.
        private readonly ConcurrentDictionary<Guid, Ship> _activeShips = new();
        private readonly object _worldLock = new();

        // Network optimizasyonu: Son broadcast edilen pozisyonları takip et
        private readonly ConcurrentDictionary<Guid, LastBroadcastData> _lastBroadcastPositions = new();
        private const float BROADCAST_POSITION_THRESHOLD = 0.1f; // 10cm hareket gerekiyor
        private const float BROADCAST_ROTATION_THRESHOLD = 2f; // 2 derece rotasyon gerekiyor

        public GameWorld(ILogger<GameWorld> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Bir oyuncunun seçtiği gemiyi oyun dünyasına ekler.
        /// </summary>
        public void AddShipToWorld(Ship ship)
        {
            if (_activeShips.TryAdd(ship.Id, ship))
            {
                _logger.LogInformation("Gemi dünyaya eklendi: ShipId={ShipId}, PlayerId={PlayerId}", ship.Id,
                    ship.PlayerId);
            }
        }

        /// <summary>
        /// Bir oyuncuya ait tüm gemileri dünyadan kaldırır.
        /// </summary>
        public List<Guid> RemoveShipsByPlayer(Guid playerId)
        {
            var shipsToRemove = _activeShips.Values.Where(s => s.PlayerId == playerId).ToList();
            var removedShipIds = new List<Guid>();

            foreach (var ship in shipsToRemove)
            {
                if (_activeShips.TryRemove(ship.Id, out _))
                {
                    // Network optimizasyonu: Bu geminin son broadcast verilerini de temizle
                    _lastBroadcastPositions.TryRemove(ship.Id, out _);
                    
                    removedShipIds.Add(ship.Id);
                    _logger.LogInformation("Gemi dünyadan kaldırıldı: ShipId={ShipId}", ship.Id);
                }
            }

            return removedShipIds;
        }

        /// <summary>
        /// Oyun dünyasında o anda aktif olan tüm gemilerin bir listesini döndürür.
        /// Worker sınıfının pozisyon güncellemelerini yayınlamak için kullanacağı metot.
        /// </summary>
        public IEnumerable<Ship> GetActiveShips()
        {
            return _activeShips.Values;
        }

        public bool TryGetShip(Guid shipId, out Ship? ship)
        {
            return _activeShips.TryGetValue(shipId, out ship);
        }

        /// <summary>
        /// Entity ID'si ile gemi bulur (NetworkIdentity EntityId için)
        /// </summary>
        public Ship? GetShipByEntityId(string entityId)
        {
            Console.WriteLine($"🔍 [GAMEWORLD] EntityId ile gemi aranıyor: {entityId}");
            Console.WriteLine($"🔍 [GAMEWORLD] Aktif gemi sayısı: {_activeShips.Count}");
            
            // EntityId genellikle ShipId.ToString() formatında
            if (Guid.TryParse(entityId, out var shipId))
            {
                var found = _activeShips.TryGetValue(shipId, out var ship) ? ship : null;
                Console.WriteLine($"🔍 [GAMEWORLD] Guid parse başarılı: {shipId}, Sonuç: {(found != null ? found.Name : "null")}");
                return found;
            }
            Console.WriteLine($"❌ [GAMEWORLD] EntityId Guid formatında değil: {entityId}");
            return null;
        }

        /// <summary>
        /// GameObject name ile gemi bulur (fallback için)
        /// </summary>
        public Ship? GetShipByName(string shipName)
        {
            Console.WriteLine($"🔍 [GAMEWORLD] Name ile gemi aranıyor: {shipName}");
            
            foreach (var kvp in _activeShips)
            {
                Console.WriteLine($"🔍 [GAMEWORLD] Kontrol edilen gemi: {kvp.Value.Name} (ID: {kvp.Key})");
            }
            
            var found = _activeShips.Values.FirstOrDefault(ship => ship.Name == shipName);
            Console.WriteLine($"🔍 [GAMEWORLD] Name ile arama sonucu: {(found != null ? found.Name : "null")}");
            return found;
        }

        /// <summary>
        /// Unity istemcisinin sahneyi oluşturması için gereken tüm veriyi paketler.
        /// </summary>
        public S2C_WorldStateData GetWorldState(Guid localPlayerId, Guid localShipId)
        {
            var worldStateDto = new S2C_WorldStateData
            {
                YourPlayerId = localPlayerId.ToString(),
                YourShipId = localShipId.ToString(),
                Entities = _activeShips.Values.Select(ship => new WorldEntityData
                {
                    EntityId = ship.Id.ToString(),
                    OwnerPlayerId = ship.PlayerId.ToString(),
                    PrefabType = $"PlayerShip_{ship.Type}", // Örn: "PlayerShip_Sloop"
                    Position = ship.Position,
                    Rotation = ship.Rotation,
                    Properties = new Dictionary<string, object>
                    {
                        { "name", ship.Name },
                        { "level", ship.Level },
                        { "currentHull", ship.CurrentHull },
                        { "maxHull", ship.MaxHull },
                        { "playerUsername", ship.Player.Username } // Sahibi olan oyuncunun adı
                    }
                }).ToList()
            };
            return worldStateDto;
        }

        /// <summary>
        /// Bir geminin aksiyon isteğini işler (örn: saldırı).
        /// </summary>
        public Task<S2C_ActionFailedData?> ProcessShipAction(Ship actingShip, C2S_PlayerActionData actionData)
        {
            return actionData.ActionType switch
            {
                "PrimaryAttack" => ProcessAttackAction(actingShip, actionData),
                // "UseAbility_Heal" => ProcessHealAbility(actingShip, actionData),
                _ => Task.FromResult<S2C_ActionFailedData?>(new S2C_ActionFailedData
                    { Reason = "Bilinmeyen aksiyon tipi." })
            };
        }

        private Task<S2C_ActionFailedData?> ProcessAttackAction(Ship attacker, C2S_PlayerActionData actionData)
        {
            // Hedef ID'si var mı ve dünyada böyle bir gemi var mı?
            if (!Guid.TryParse(actionData.TargetEntityId, out var targetShipId) ||
                !_activeShips.TryGetValue(targetShipId, out var targetShip))
            {
                return Task.FromResult<S2C_ActionFailedData?>(new S2C_ActionFailedData
                    { Reason = "Hedef bulunamadı." });
            }

            // Menzil kontrolü
            var distance = Vector3.Distance(attacker.Position, targetShip.Position);
            var attackRange = 25f; // TODO: Bu değeri geminin statlarından al
            if (distance > attackRange)
            {
                return Task.FromResult<S2C_ActionFailedData?>(new S2C_ActionFailedData
                    { Reason = "Hedef menzil dışında." });
            }

            // TODO: Cooldown (bekleme süresi) kontrolü

            // Hasarı hesapla
            var damage = 25; // TODO: Bu değeri geminin statlarından ve gülle tipinden hesapla

            // Entity'nin kendi metodunu kullanarak hasarı uygula
            targetShip.TakeDamage(damage);

            _logger.LogInformation("Saldırı işlendi: Attacker={AttackerId}, Target={TargetId}, Damage={Damage}",
                attacker.Id, targetShip.Id, damage);

            // Başarılı olduğuna dair null dönüyoruz.
            // Gerçek hasar ve can güncellemesi ayrı bir S2C_HealthUpdate mesajıyla tüm client'lara yayınlanacak.
            return Task.FromResult<S2C_ActionFailedData?>(null);
        }

        /// <summary>
        /// Bir geminin pozisyon ve rotasyon verilerini günceller.
        /// </summary>
        public void UpdateShipTransform(Guid shipId, Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            if (_activeShips.TryGetValue(shipId, out var ship))
            {
                ship.UpdateTransform(position, rotation);
                ;
                // Velocity şimdilik ship entity'sinde saklanmıyor, gerekirse Ship domain modelini güncelle
                _logger.LogDebug("Gemi pozisyonu güncellendi: ShipId={ShipId}, Position={Position}", shipId, position);
            }
        }

        /// <summary>
        /// Oyunun ana döngüsü. Her tick'te çağrılır.
        /// </summary>
        public void Update()
        {
            lock (_worldLock)
            {
                // Bu metot içinde NPC'lerin yapay zekası, mermilerin hareketi,
                // periyodik can/vigor yenilenmesi gibi işlemler yapılabilir.
            }
        }

        /// <summary>
        /// NETWORK OPTIMIZASYON: Pozisyonu değişen gemileri döndürür.
        /// </summary>
        public List<Ship> GetShipsWithChangedPositions()
        {
            var changedShips = new List<Ship>();

            foreach (var ship in _activeShips.Values)
            {
                // Bu geminin daha önce broadcast edilmiş pozisyonu var mı?
                if (!_lastBroadcastPositions.TryGetValue(ship.Id, out var lastBroadcast))
                {
                    // İlk defa - değişiklik var demektir
                    changedShips.Add(ship);
                    continue;
                }

                // Pozisyon/rotasyon değişikliği kontrolü
                var positionChanged = Vector3.Distance(ship.Position, lastBroadcast.Position) >= BROADCAST_POSITION_THRESHOLD;
                var rotationChanged = QuaternionAngle(ship.Rotation, lastBroadcast.Rotation) >= BROADCAST_ROTATION_THRESHOLD;

                if (positionChanged || rotationChanged)
                {
                    changedShips.Add(ship);
                }
            }

            return changedShips;
        }

        /// <summary>
        /// Son broadcast edilen pozisyonları günceller.
        /// </summary>
        public void UpdateLastBroadcastPositions(List<Ship> broadcastedShips)
        {
            foreach (var ship in broadcastedShips)
            {
                _lastBroadcastPositions.AddOrUpdate(ship.Id, 
                    new LastBroadcastData { Position = ship.Position, Rotation = ship.Rotation },
                    (key, existing) => { existing.Position = ship.Position; existing.Rotation = ship.Rotation; return existing; });
            }
        }

        /// <summary>
        /// Quaternion arasındaki açıyı hesaplar (Unity'deki Quaternion.Angle benzeri).
        /// </summary>
        private static float QuaternionAngle(Quaternion a, Quaternion b)
        {
            var dot = Math.Abs(Quaternion.Dot(a, b));
            return (float)(Math.Acos(Math.Min(dot, 1.0)) * 2.0 * 180.0 / Math.PI);
        }
    }

    /// <summary>
    /// Son broadcast edilen pozisyon/rotasyon verilerini tutar.
    /// </summary>
    public class LastBroadcastData
    {
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
    }
}