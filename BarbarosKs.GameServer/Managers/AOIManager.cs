using System.Collections.Concurrent;
using System.Numerics;
using BarbarosKs.Domain.Entities;
using BarbarosKs.GameServer.World;
using BarbarosKs.Shared.DTOs;
using Microsoft.Extensions.Logging;
using Vector3 = System.Numerics.Vector3;

namespace BarbarosKs.GameServer.Managers
{
    /// <summary>
    /// Area of Interest (AOI) Manager
    /// 200m radius içindeki veriyi optimize ederek gönderir
    /// Performans için kritik sistem
    /// </summary>
    public class AOIManager
    {
        private readonly ILogger<AOIManager> _logger;
        private readonly GameWorld _gameWorld;
        
        // AOI configuration
        private const float AOI_RADIUS = 200.0f; // 200 metre
        private const float AOI_RADIUS_SQUARED = AOI_RADIUS * AOI_RADIUS; // Optimizasyon için
        private const float UPDATE_THRESHOLD = 10.0f; // 10m hareket gerekiyor update için
        
        // Player AOI tracking
        private readonly ConcurrentDictionary<Guid, PlayerAOI> _playerAOIs = new();
        private readonly ConcurrentDictionary<Guid, DateTime> _lastAOIUpdate = new();

        public AOIManager(ILogger<AOIManager> logger, GameWorld gameWorld)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _gameWorld = gameWorld ?? throw new ArgumentNullException(nameof(gameWorld));
        }

        /// <summary>
        /// Oyuncunun AOI'sini günceller ve değişiklikleri döndürür
        /// </summary>
        public AOIUpdateResult UpdatePlayerAOI(Guid playerId, Guid shipId, Vector3 currentPosition)
        {
            try
            {
                // Mevcut AOI'yi al veya oluştur
                if (!_playerAOIs.TryGetValue(playerId, out var currentAOI))
                {
                    currentAOI = new PlayerAOI
                    {
                        PlayerId = playerId,
                        ShipId = shipId,
                        CenterPosition = currentPosition,
                        VisibleShips = new HashSet<Guid>(),
                        LastUpdate = DateTime.UtcNow
                    };
                    _playerAOIs.TryAdd(playerId, currentAOI);
                }

                // Position değişikliği kontrolü
                var distanceMoved = Vector3.Distance(currentAOI.CenterPosition, currentPosition);
                var timeSinceLastUpdate = DateTime.UtcNow - currentAOI.LastUpdate;
                
                // Update gerekli mi?
                if (distanceMoved < UPDATE_THRESHOLD && timeSinceLastUpdate.TotalSeconds < 2)
                {
                    return new AOIUpdateResult { RequiresUpdate = false };
                }

                // Yeni AOI hesapla
                var newVisibleShips = CalculateVisibleShips(currentPosition, shipId);
                
                // Değişiklikleri tespit et
                var enteredShips = newVisibleShips.Except(currentAOI.VisibleShips).ToList();
                var exitedShips = currentAOI.VisibleShips.Except(newVisibleShips).ToList();

                // AOI'yi güncelle
                currentAOI.CenterPosition = currentPosition;
                currentAOI.VisibleShips = newVisibleShips;
                currentAOI.LastUpdate = DateTime.UtcNow;

                _logger.LogDebug("AOI updated for player {PlayerId}: +{Entered} -{Exited} ships", 
                    playerId, enteredShips.Count, exitedShips.Count);

                return new AOIUpdateResult
                {
                    RequiresUpdate = enteredShips.Any() || exitedShips.Any(),
                    EnteredShips = enteredShips,
                    ExitedShips = exitedShips,
                    CurrentVisibleShips = newVisibleShips.ToList(),
                    AOICenter = currentPosition,
                    AOIRadius = AOI_RADIUS
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating AOI for player {PlayerId}", playerId);
                return new AOIUpdateResult { RequiresUpdate = false };
            }
        }

        /// <summary>
        /// Belirtilen pozisyon etrafında görülebilir gemileri hesaplar
        /// </summary>
        private HashSet<Guid> CalculateVisibleShips(Vector3 centerPosition, Guid excludeShipId)
        {
            var visibleShips = new HashSet<Guid>();
            
            foreach (var ship in _gameWorld.GetActiveShips())
            {
                // Kendi gemisini dahil etme
                if (ship.Id == excludeShipId)
                    continue;
                
                // Distance check (squared distance for performance)
                var distanceSquared = Vector3.DistanceSquared(centerPosition, ship.Position);
                if (distanceSquared <= AOI_RADIUS_SQUARED)
                {
                    visibleShips.Add(ship.Id);
                }
            }
            
            return visibleShips;
        }

        /// <summary>
        /// Oyuncunun AOI'si içindeki ship verilerini getirir
        /// </summary>
        public AOIWorldData GetAOIWorldData(Guid playerId, Guid playerShipId)
        {
            try
            {
                if (!_playerAOIs.TryGetValue(playerId, out var aoi))
                {
                    return new AOIWorldData { Ships = new List<AOIShipData>() };
                }

                var aoiShips = new List<AOIShipData>();
                
                foreach (var shipId in aoi.VisibleShips)
                {
                    if (_gameWorld.TryGetShip(shipId, out var ship))
                    {
                        aoiShips.Add(new AOIShipData
                        {
                            ShipId = ship.Id,
                            PlayerId = ship.PlayerId,
                            Name = ship.Name,
                            Position = ship.Position,
                            Rotation = ship.Rotation,
                            CurrentHull = ship.CurrentHull,
                            MaxHull = ship.MaxHull,
                            Level = ship.Level,
                            ShipType = ship.Type.ToString(),
                            Distance = Vector3.Distance(aoi.CenterPosition, ship.Position),
                            IsInCombat = ship.IsInCombat,
                            PlayerName = ship.Player?.Username ?? "Unknown"
                        });
                    }
                }

                // Distance'a göre sırala (en yakından uzağa)
                aoiShips.Sort((a, b) => a.Distance.CompareTo(b.Distance));

                return new AOIWorldData
                {
                    Ships = aoiShips,
                    AOICenter = aoi.CenterPosition,
                    AOIRadius = AOI_RADIUS,
                    TotalShipsInRange = aoiShips.Count,
                    LastUpdate = aoi.LastUpdate
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting AOI world data for player {PlayerId}", playerId);
                return new AOIWorldData { Ships = new List<AOIShipData>() };
            }
        }

        /// <summary>
        /// Oyuncu disconnected olduğunda AOI'sini temizler
        /// </summary>
        public void RemovePlayerAOI(Guid playerId)
        {
            _playerAOIs.TryRemove(playerId, out _);
            _lastAOIUpdate.TryRemove(playerId, out _);
            _logger.LogDebug("Removed AOI for player {PlayerId}", playerId);
        }

        /// <summary>
        /// Combat range içindeki düşmanları bulur
        /// </summary>
        public List<Guid> GetEnemiesInCombatRange(Guid attackerShipId, Vector3 attackerPosition, float combatRange)
        {
            var enemiesInRange = new List<Guid>();
            var combatRangeSquared = combatRange * combatRange;

            foreach (var ship in _gameWorld.GetActiveShips())
            {
                if (ship.Id == attackerShipId)
                    continue;

                var distanceSquared = Vector3.DistanceSquared(attackerPosition, ship.Position);
                if (distanceSquared <= combatRangeSquared)
                {
                    enemiesInRange.Add(ship.Id);
                }
            }

            return enemiesInRange;
        }

        /// <summary>
        /// AOI statistics
        /// </summary>
        public AOIStatistics GetAOIStatistics()
        {
            var totalPlayers = _playerAOIs.Count;
            var totalVisibleShips = _playerAOIs.Values.Sum(aoi => aoi.VisibleShips.Count);
            var averageVisibleShips = totalPlayers > 0 ? (float)totalVisibleShips / totalPlayers : 0;

            return new AOIStatistics
            {
                TotalTrackedPlayers = totalPlayers,
                TotalVisibleShips = totalVisibleShips,
                AverageVisibleShipsPerPlayer = averageVisibleShips,
                AOIRadius = AOI_RADIUS,
                UpdateThreshold = UPDATE_THRESHOLD
            };
        }

        /// <summary>
        /// Performance cleanup - eski AOI'leri temizler
        /// </summary>
        public void PerformCleanup()
        {
            var cutoff = DateTime.UtcNow.AddMinutes(-10);
            var expiredPlayers = _playerAOIs.Where(kvp => kvp.Value.LastUpdate < cutoff)
                                           .Select(kvp => kvp.Key)
                                           .ToList();

            foreach (var playerId in expiredPlayers)
            {
                RemovePlayerAOI(playerId);
            }

            if (expiredPlayers.Any())
            {
                _logger.LogInformation("Cleaned up {Count} expired AOIs", expiredPlayers.Count);
            }
        }
    }

    #region Supporting Classes

    public class PlayerAOI
    {
        public Guid PlayerId { get; set; }
        public Guid ShipId { get; set; }
        public Vector3 CenterPosition { get; set; }
        public HashSet<Guid> VisibleShips { get; set; } = new();
        public DateTime LastUpdate { get; set; }
    }

    public class AOIUpdateResult
    {
        public bool RequiresUpdate { get; set; }
        public List<Guid> EnteredShips { get; set; } = new();
        public List<Guid> ExitedShips { get; set; } = new();
        public List<Guid> CurrentVisibleShips { get; set; } = new();
        public Vector3 AOICenter { get; set; }
        public float AOIRadius { get; set; }
    }

    public class AOIWorldData
    {
        public List<AOIShipData> Ships { get; set; } = new();
        public Vector3 AOICenter { get; set; }
        public float AOIRadius { get; set; }
        public int TotalShipsInRange { get; set; }
        public DateTime LastUpdate { get; set; }
    }

    public class AOIShipData
    {
        public Guid ShipId { get; set; }
        public Guid PlayerId { get; set; }
        public string Name { get; set; } = string.Empty;
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public float CurrentHull { get; set; }
        public float MaxHull { get; set; }
        public int Level { get; set; }
        public string ShipType { get; set; } = string.Empty;
        public float Distance { get; set; }
        public bool IsInCombat { get; set; }
        public string PlayerName { get; set; } = string.Empty;
    }

    public class AOIStatistics
    {
        public int TotalTrackedPlayers { get; set; }
        public int TotalVisibleShips { get; set; }
        public float AverageVisibleShipsPerPlayer { get; set; }
        public float AOIRadius { get; set; }
        public float UpdateThreshold { get; set; }
    }

    #endregion
} 