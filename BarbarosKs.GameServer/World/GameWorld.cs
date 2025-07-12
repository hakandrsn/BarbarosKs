using System.Collections.Concurrent;
using System.Numerics;
using BarbarosKs.Domain.Entities; // Domain entity'lerini kullanmak için
using BarbarosKs.Shared.DTOs; // Gerçek zamanlı oyun DTO'larını kullanmak için
using BarbarosKs.GameServer.Managers;
using static BarbarosKs.GameServer.Managers.GameStateManager; // ShipPosition sınıfını kullanmak için
using Vector3 = System.Numerics.Vector3; // System.Numerics.Vector3 kullanımı

namespace BarbarosKs.GameServer.World
{
    /// <summary>
    /// Oyun dünyasındaki tüm aktif varlıkları (gemiler, NPC'ler) yönetir,
    /// oyun döngüsünü çalıştırır ve aksiyonları işler.
    /// MMO manager'ları ile entegre edilmiş
    /// </summary>
    public class GameWorld
    {
        private ILogger<GameWorld> _logger;
        private ShipStatsManager? _shipStatsManager;
        private GameStateManager? _gameStateManager;
        private CombatManager? _combatManager;
        private AOIManager? _aoiManager;
        private AmmoManager? _ammoManager;
        private AbilityManager? _abilityManager;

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
        /// Manager'ları inject eder (circular dependency'yi önlemek için)
        /// </summary>
        public void InjectManagers(
            ShipStatsManager shipStatsManager, 
            GameStateManager gameStateManager, 
            CombatManager combatManager,
            AOIManager aoiManager,
            AmmoManager ammoManager,
            AbilityManager abilityManager)
        {
            
            _shipStatsManager = shipStatsManager;
            _gameStateManager = gameStateManager;
            _combatManager = combatManager;
            _aoiManager = aoiManager;
            _ammoManager = ammoManager;
            _abilityManager = abilityManager;
            
            // Cross-manager injections
            combatManager.InjectManagers(ammoManager, aoiManager);
        }

        /// <summary>
        /// Bir oyuncunun seçtiği gemiyi oyun dünyasına ekler.
        /// </summary>
        public async Task AddShipToWorldAsync(Ship ship)
        {
            if (_activeShips.TryAdd(ship.Id, ship))
            {
                _logger.LogInformation("Gemi dünyaya eklendi: ShipId={ShipId}, PlayerId={PlayerId}", ship.Id,
                    ship.PlayerId);
                
                // Ammo sistemini başlat
                if (_ammoManager != null)
                {
                    await _ammoManager.InitializeShipAmmoAsync(ship.Id);
                }

                // Ability sistemini başlat
                if (_abilityManager != null)
                {
                    _abilityManager.InitializeShipAbilities(ship.Id, ship.Level);
                }

                // AOI sistemini başlat
                if (_aoiManager != null)
                {
                    _aoiManager.UpdatePlayerAOI(ship.PlayerId, ship.Id, ship.Position);
                }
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
                    
                    // Manager cleanup
                    if (_ammoManager != null)
                    {
                        _ammoManager.RemoveShipAmmoState(ship.Id);
                    }
                    
                    if (_abilityManager != null)
                    {
                        _abilityManager.RemoveShipAbilityState(ship.Id);
                    }
                    
                    if (_aoiManager != null)
                    {
                        _aoiManager.RemovePlayerAOI(ship.PlayerId);
                    }
                    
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
        /// Yeni CombatManager ile entegre edilmiş
        /// </summary>
        public async Task<S2C_ActionFailedData?> ProcessShipAction(Ship actingShip, C2S_PlayerActionData actionData)
        {
            if (_combatManager == null)
            {
                return new S2C_ActionFailedData { Reason = "Combat system not initialized" };
            }

            try
            {
                var result = actionData.ActionType switch
                {
                    "PrimaryAttack" => await ProcessPrimaryAttackAction(actingShip, actionData),
                    "UseAbility_Heal" => await ProcessSpecialAbilityAction(actingShip, "heal"),
                    "UseAbility_Rage" => await ProcessSpecialAbilityAction(actingShip, "rage"),
                    "UseAbility_Shield" => await ProcessSpecialAbilityAction(actingShip, "shield"),
                    "UseAbility_AOE" => await ProcessAOEAttackAction(actingShip, actionData),
                    _ => await Task.FromResult(new S2C_ActionFailedData { Reason = "Bilinmeyen aksiyon tipi." })
                };

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing ship action for {ShipId}", actingShip.Id);
                return new S2C_ActionFailedData { Reason = "Internal server error" };
            }
        }

        /// <summary>
        /// Primary attack - CombatManager ile
        /// </summary>
        private async Task<S2C_ActionFailedData?> ProcessPrimaryAttackAction(Ship actingShip, C2S_PlayerActionData actionData)
        {
            if (!Guid.TryParse(actionData.TargetEntityId, out var targetShipId))
            {
                return new S2C_ActionFailedData { Reason = "Invalid target ID" };
            }

            var combatResult = await _combatManager!.ProcessPrimaryAttackAsync(actingShip.Id, targetShipId);
            
            return combatResult.IsSuccess ? null : new S2C_ActionFailedData { Reason = combatResult.Message };
        }

        /// <summary>
        /// Special abilities - CombatManager ile
        /// </summary>
        private async Task<S2C_ActionFailedData?> ProcessSpecialAbilityAction(Ship actingShip, string abilityType)
        {
            var combatResult = await _combatManager!.ProcessSpecialAbilityAsync(actingShip.Id, abilityType);
            
            return combatResult.IsSuccess ? null : new S2C_ActionFailedData { Reason = combatResult.Message };
        }

        /// <summary>
        /// AOE attack - CombatManager ile
        /// </summary>
        private async Task<S2C_ActionFailedData?> ProcessAOEAttackAction(Ship actingShip, C2S_PlayerActionData actionData)
        {
            if (!Guid.TryParse(actionData.TargetEntityId, out var targetShipId))
            {
                return new S2C_ActionFailedData { Reason = "Invalid target ID" };
            }

            var combatResult = await _combatManager!.ProcessSpecialAbilityAsync(actingShip.Id, "aoe", targetShipId);
            
            return combatResult.IsSuccess ? null : new S2C_ActionFailedData { Reason = combatResult.Message };
        }



        /// <summary>
        /// Bir geminin pozisyon ve rotasyon verilerini günceller.
        /// GameStateManager ile senkronize edilmiş
        /// </summary>
        public async Task UpdateShipTransformAsync(Guid shipId, Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            if (_activeShips.TryGetValue(shipId, out var ship))
            {
                ship.UpdateTransform(position, rotation);
                
                // GameStateManager ile position sync - TIP FIX: Doğru ShipPosition oluşturma
                if (_gameStateManager != null)
                {
                    // var shipPosition = new GameStateManager.ShipPosition
                    // {
                    //     Position = position,        // System.Numerics.Vector3
                    //     Rotation = rotation,        // System.Numerics.Quaternion
                    //     Velocity = velocity,        // System.Numerics.Vector3
                    //     Timestamp = DateTime.UtcNow
                    // };
                    
                    // await _gameStateManager.UpdateShipPositionAsync(shipId, shipPosition);
                }
                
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