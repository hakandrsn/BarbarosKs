using System.Text.Json;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.WebAPI.Redis;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace BarbarosKs.WebAPI.Managers
{
    /// <summary>
    /// Redis tabanlı aktif gülle yönetim sistemi
    /// Performans için gülle bilgilerini Redis'te tutar
    /// </summary>
    public class ActiveCannonballManager
    {
        private readonly ILogger<ActiveCannonballManager> _logger;
        private readonly RedisManager _redisManager;
        private readonly IServiceScopeFactory _scopeFactory;

        // Redis TTL settings
        private readonly TimeSpan _cannonballTTL = TimeSpan.FromHours(12);
        private readonly TimeSpan _inventoryTTL = TimeSpan.FromHours(6);

        public ActiveCannonballManager(
            ILogger<ActiveCannonballManager> logger,
            RedisManager redisManager,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _redisManager = redisManager ?? throw new ArgumentNullException(nameof(redisManager));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        }

        #region Active Cannonball Management

        /// <summary>
        /// Oyuncunun aktif güllesini Redis'ten alır
        /// </summary>
        public async Task<ActiveCannonballData?> GetActiveCannonballAsync(Guid playerId)
        {
            try
            {
                var key = RedisKeyManager.GetPlayerActiveCannonballKey(playerId);
                var activeCannonball = await _redisManager.GetAsync<ActiveCannonballData>(key);

                if (activeCannonball == null)
                {
                    // Redis'te yok, DB'den yükle
                    activeCannonball = await LoadActiveCannonballFromDbAsync(playerId);
                    if (activeCannonball != null)
                    {
                        await _redisManager.SetAsync(key, activeCannonball, _cannonballTTL);
                    }
                }

                return activeCannonball;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting active cannonball for player: {PlayerId}", playerId);
                return await LoadActiveCannonballFromDbAsync(playerId); // Fallback to DB
            }
        }

        /// <summary>
        /// Oyuncunun aktif güllesini değiştirir
        /// </summary>
        public async Task<bool> SetActiveCannonballAsync(Guid playerId, int cannonballCode)
        {
            try
            {
                // Önce inventory'de bu gülle var mı kontrol et
                var inventory = await GetPlayerCannonballInventoryAsync(playerId);
                var cannonballInInventory = inventory.FirstOrDefault(c => c.CannonballCode == cannonballCode);

                if (cannonballInInventory == null || cannonballInInventory.Quantity <= 0)
                {
                    _logger.LogWarning("Cannonball not found in inventory or zero quantity: {PlayerId}, {CannonballCode}", 
                        playerId, cannonballCode);
                    return false;
                }

                // Active cannonball oluştur/güncelle
                var activeCannonball = new ActiveCannonballData
                {
                    PlayerId = playerId,
                    CannonballCode = cannonballCode,
                    Quantity = cannonballInInventory.Quantity,
                    LastUpdated = DateTime.UtcNow
                };

                // Redis'e kaydet
                var key = RedisKeyManager.GetPlayerActiveCannonballKey(playerId);
                await _redisManager.SetAsync(key, activeCannonball, _cannonballTTL);

                // DB'ye de kaydet
                await UpdateActiveCannonballInDbAsync(playerId, cannonballCode);

                _logger.LogInformation("Active cannonball updated: {PlayerId} -> {CannonballCode}", 
                    playerId, cannonballCode);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting active cannonball: {PlayerId}, {CannonballCode}", 
                    playerId, cannonballCode);
                return false;
            }
        }

        /// <summary>
        /// Aktif gülleden mühimmat tüketir (saldırı sırasında)
        /// </summary>
        public async Task<bool> ConsumeActiveCannonballAsync(Guid playerId, int quantity = 1)
        {
            try
            {
                var activeCannonball = await GetActiveCannonballAsync(playerId);
                if (activeCannonball == null)
                {
                    _logger.LogWarning("No active cannonball found for player: {PlayerId}", playerId);
                    return false;
                }

                if (activeCannonball.Quantity < quantity)
                {
                    _logger.LogWarning("Insufficient active cannonball quantity: {PlayerId}, Available: {Available}, Required: {Required}", 
                        playerId, activeCannonball.Quantity, quantity);
                    return false;
                }

                // Quantity azalt
                activeCannonball.Quantity -= quantity;
                activeCannonball.LastUpdated = DateTime.UtcNow;

                // Redis'i güncelle
                var key = RedisKeyManager.GetPlayerActiveCannonballKey(playerId);
                await _redisManager.SetAsync(key, activeCannonball, _cannonballTTL);

                // Inventory'yi de güncelle (Redis + eventually DB)
                await UpdateCannonballInventoryQuantityAsync(playerId, activeCannonball.CannonballCode, -quantity);

                _logger.LogDebug("Active cannonball consumed: {PlayerId}, Code: {CannonballCode}, Remaining: {Remaining}", 
                    playerId, activeCannonball.CannonballCode, activeCannonball.Quantity);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consuming active cannonball: {PlayerId}", playerId);
                return false;
            }
        }

        #endregion

        #region Cannonball Inventory Management

        /// <summary>
        /// Oyuncunun tüm gülle envanterini Redis'ten alır
        /// </summary>
        public async Task<List<CannonballInventoryItem>> GetPlayerCannonballInventoryAsync(Guid playerId)
        {
            try
            {
                var key = RedisKeyManager.GetPlayerCannonballInventoryKey(playerId);
                var inventory = await _redisManager.GetAsync<List<CannonballInventoryItem>>(key);

                if (inventory == null)
                {
                    // Redis'te yok, DB'den yükle
                    inventory = await LoadCannonballInventoryFromDbAsync(playerId);
                    if (inventory.Any())
                    {
                        await _redisManager.SetAsync(key, inventory, _inventoryTTL);
                    }
                }

                return inventory ?? new List<CannonballInventoryItem>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting cannonball inventory for player: {PlayerId}", playerId);
                return await LoadCannonballInventoryFromDbAsync(playerId); // Fallback
            }
        }

        /// <summary>
        /// Gülle inventory'sinde quantity değişikliği (+ ekle, - azalt)
        /// </summary>
        private async Task UpdateCannonballInventoryQuantityAsync(Guid playerId, int cannonballCode, int quantityChange)
        {
            try
            {
                var inventory = await GetPlayerCannonballInventoryAsync(playerId);
                var item = inventory.FirstOrDefault(i => i.CannonballCode == cannonballCode);

                if (item != null)
                {
                    item.Quantity = Math.Max(0, item.Quantity + quantityChange);
                    item.LastUpdated = DateTime.UtcNow;
                }
                else if (quantityChange > 0)
                {
                    // Yeni item ekle
                    inventory.Add(new CannonballInventoryItem
                    {
                        CannonballCode = cannonballCode,
                        Quantity = quantityChange,
                        LastUpdated = DateTime.UtcNow
                    });
                }

                // Redis'i güncelle
                var key = RedisKeyManager.GetPlayerCannonballInventoryKey(playerId);
                await _redisManager.SetAsync(key, inventory, _inventoryTTL);

                _logger.LogDebug("Cannonball inventory updated: {PlayerId}, Code: {CannonballCode}, Change: {Change}", 
                    playerId, cannonballCode, quantityChange);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cannonball inventory: {PlayerId}", playerId);
            }
        }

        #endregion

        #region Player Session Management

        /// <summary>
        /// Oyuncu bağlandığında gülle bilgilerini Redis'e yükler
        /// </summary>
        public async Task OnPlayerConnectedAsync(Guid playerId)
        {
            try
            {
                // Active cannonball'ı yükle
                await GetActiveCannonballAsync(playerId);
                
                // Inventory'yi yükle
                await GetPlayerCannonballInventoryAsync(playerId);

                _logger.LogInformation("Player cannonball data loaded to Redis: {PlayerId}", playerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading player cannonball data: {PlayerId}", playerId);
            }
        }

        /// <summary>
        /// Oyuncu bağlantısı kesildiğinde Redis'teki verileri DB'ye sync eder
        /// </summary>
        public async Task OnPlayerDisconnectedAsync(Guid playerId)
        {
            try
            {
                // Active cannonball'ı DB'ye sync et
                var activeCannonball = await GetActiveCannonballAsync(playerId);
                if (activeCannonball != null)
                {
                    await UpdateActiveCannonballInDbAsync(playerId, activeCannonball.CannonballCode);
                }

                // Inventory'yi DB'ye sync et
                await SyncInventoryToDbAsync(playerId);

                // Redis'ten temizle (opsiyonel - TTL ile de temizlenir)
                await CleanupPlayerDataAsync(playerId);

                _logger.LogInformation("Player cannonball data synced to DB and cleaned: {PlayerId}", playerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing player cannonball data: {PlayerId}", playerId);
            }
        }

        #endregion

        #region Database Operations

        private async Task<ActiveCannonballData?> LoadActiveCannonballFromDbAsync(Guid playerId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .FirstOrDefaultAsync(s => s.PlayerId == playerId);

                if (ship?.ActiveCannonballCode == null)
                {
                    return null;
                }

                var activeCannonball = ship.Inventory
                    .FirstOrDefault(sc => sc.ItemCode == ship.ActiveCannonballCode.Value && sc.Location == ItemLocation.AmmoSlot);

                if (activeCannonball == null)
                {
                    return null;
                }

                return new ActiveCannonballData
                {
                    PlayerId = playerId,
                    CannonballCode = activeCannonball.ItemCode,
                    Quantity = activeCannonball.Quantity,
                    LastUpdated = DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading active cannonball from DB: {PlayerId}", playerId);
                return null;
            }
        }

        private async Task<List<CannonballInventoryItem>> LoadCannonballInventoryFromDbAsync(Guid playerId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .FirstOrDefaultAsync(s => s.PlayerId == playerId);

                if (ship == null)
                {
                    return new List<CannonballInventoryItem>();
                }

                return ship.Inventory
                    .Where(sc => sc.Location == ItemLocation.AmmoSlot && sc.Quantity > 0)
                    .Select(sc => new CannonballInventoryItem
                    {
                        CannonballCode = sc.ItemCode,
                        Quantity = sc.Quantity,
                        LastUpdated = DateTime.UtcNow
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading cannonball inventory from DB: {PlayerId}", playerId);
                return new List<CannonballInventoryItem>();
            }
        }

        private async Task UpdateActiveCannonballInDbAsync(Guid playerId, int cannonballCode)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships.FirstOrDefaultAsync(s => s.PlayerId == playerId);
                if (ship != null)
                {
                    ship.SetActiveCannonball(cannonballCode);
                    await context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating active cannonball in DB: {PlayerId}", playerId);
            }
        }

        private async Task SyncInventoryToDbAsync(Guid playerId)
        {
            try
            {
                var inventory = await GetPlayerCannonballInventoryAsync(playerId);
                if (!inventory.Any()) return;

                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .FirstOrDefaultAsync(s => s.PlayerId == playerId);

                if (ship == null) return;

                foreach (var item in inventory)
                {
                    var dbItem = ship.Inventory
                        .FirstOrDefault(sc => sc.ItemCode == item.CannonballCode && sc.Location == ItemLocation.AmmoSlot);

                    if (dbItem != null)
                    {
                        dbItem.SetQuantity(item.Quantity);
                    }
                    else if (item.Quantity > 0)
                    {
                        // Add new item if not exists
                         ship.Inventory.Add(new ShipItem
                         {
                             ShipId = ship.Id,
                             ItemCode = item.CannonballCode,
                             Quantity = item.Quantity,
                             Location = ItemLocation.AmmoSlot
                         });
                    }
                }

                await context.SaveChangesAsync();
                _logger.LogDebug("Cannonball inventory synced to DB: {PlayerId}", playerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing inventory to DB: {PlayerId}", playerId);
            }
        }

        private async Task CleanupPlayerDataAsync(Guid playerId)
        {
            try
            {
                var keys = new[]
                {
                    RedisKeyManager.GetPlayerActiveCannonballKey(playerId),
                    RedisKeyManager.GetPlayerCannonballInventoryKey(playerId)
                };

                await _redisManager.DeleteAsync(keys.ToArray());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up player data: {PlayerId}", playerId);
            }
        }

        #endregion

        #region Inventory Change Hooks (Purchase/Sale)

        /// <summary>
        /// Gülle satın alındığında Redis inventory'sini günceller
        /// </summary>
        public async Task OnCannonballPurchasedAsync(Guid playerId, int cannonballCode, int quantity)
        {
            try
            {
                await UpdateCannonballInventoryQuantityAsync(playerId, cannonballCode, quantity);
                
                _logger.LogInformation("💰 Cannonball purchased and Redis updated: PlayerId={PlayerId}, Code={CannonballCode}, Quantity=+{Quantity}",
                    playerId, cannonballCode, quantity);

                // Auto-sync to DB if large purchase
                if (quantity >= 100)
                {
                    await SyncInventoryToDbAsync(playerId);
                    _logger.LogInformation("📝 Large purchase auto-synced to DB: PlayerId={PlayerId}", playerId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling cannonball purchase: PlayerId={PlayerId}, Code={CannonballCode}", 
                    playerId, cannonballCode);
            }
        }

        /// <summary>
        /// Gülle satıldığında Redis inventory'sini günceller
        /// </summary>
        public async Task OnCannonballSoldAsync(Guid playerId, int cannonballCode, int quantity)
        {
            try
            {
                await UpdateCannonballInventoryQuantityAsync(playerId, cannonballCode, -quantity);
                
                _logger.LogInformation("💸 Cannonball sold and Redis updated: PlayerId={PlayerId}, Code={CannonballCode}, Quantity=-{Quantity}",
                    playerId, cannonballCode, quantity);

                // Check if active cannonball was sold and quantity is now 0
                var activeCannonball = await GetActiveCannonballAsync(playerId);
                if (activeCannonball?.CannonballCode == cannonballCode && activeCannonball.Quantity <= 0)
                {
                    await AutoSwitchToAvailableCannonballAsync(playerId);
                }

                // Auto-sync to DB for critical changes
                await SyncInventoryToDbAsync(playerId);
                _logger.LogInformation("📝 Sale auto-synced to DB: PlayerId={PlayerId}", playerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling cannonball sale: PlayerId={PlayerId}, Code={CannonballCode}", 
                    playerId, cannonballCode);
            }
        }

        /// <summary>
        /// Aktif gülle bittiğinde otomatik olarak mevcut başka bir gülleye geçer
        /// </summary>
        private async Task AutoSwitchToAvailableCannonballAsync(Guid playerId)
        {
            try
            {
                var inventory = await GetPlayerCannonballInventoryAsync(playerId);
                var availableCannonball = inventory.FirstOrDefault(c => c.Quantity > 0);

                if (availableCannonball != null)
                {
                    var switched = await SetActiveCannonballAsync(playerId, availableCannonball.CannonballCode);
                    if (switched)
                    {
                        _logger.LogInformation("🔄 Auto-switched to available cannonball: PlayerId={PlayerId}, NewCode={CannonballCode}",
                            playerId, availableCannonball.CannonballCode);
                    }
                }
                else
                {
                    _logger.LogWarning("⚠️ No cannonballs available for auto-switch: PlayerId={PlayerId}", playerId);
                    
                    // Clear active cannonball
                    var key = RedisKeyManager.GetPlayerActiveCannonballKey(playerId);
                    await _redisManager.DeleteAsync(key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in auto-switch cannonball: PlayerId={PlayerId}", playerId);
            }
        }

        /// <summary>
        /// İtem crafting/production sonrası gülle inventory güncelleme
        /// </summary>
        public async Task OnCannonballCraftedAsync(Guid playerId, int cannonballCode, int quantity)
        {
            try
            {
                await UpdateCannonballInventoryQuantityAsync(playerId, cannonballCode, quantity);
                
                _logger.LogInformation("🔨 Cannonball crafted and Redis updated: PlayerId={PlayerId}, Code={CannonballCode}, Quantity=+{Quantity}",
                    playerId, cannonballCode, quantity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling cannonball crafting: PlayerId={PlayerId}, Code={CannonballCode}", 
                    playerId, cannonballCode);
            }
        }

        #endregion

        #region Critical Ammo Management

        /// <summary>
        /// Gülle tüketimi sonrası kritik seviye kontrolü
        /// </summary>
        public async Task CheckCriticalAmmoLevelAsync(Guid playerId)
        {
            try
            {
                var activeCannonball = await GetActiveCannonballAsync(playerId);
                if (activeCannonball == null) return;

                // Kritik seviye: 10 adet altı
                if (activeCannonball.Quantity <= 10)
                {
                    _logger.LogWarning("⚠️ CRITICAL AMMO LEVEL: PlayerId={PlayerId}, Code={CannonballCode}, Remaining={Quantity}",
                        playerId, activeCannonball.CannonballCode, activeCannonball.Quantity);

                    // Kritik seviyede DB'ye sync et
                    await SyncInventoryToDbAsync(playerId);
                    
                    // If quantity is 0, auto-switch
                    if (activeCannonball.Quantity <= 0)
                    {
                        await AutoSwitchToAvailableCannonballAsync(playerId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking critical ammo level: PlayerId={PlayerId}", playerId);
            }
        }

        /// <summary>
        /// Enhanced consume method with critical level check
        /// </summary>
        public async Task<bool> ConsumeActiveCannonballWithCheckAsync(Guid playerId, int quantity = 1)
        {
            var consumed = await ConsumeActiveCannonballAsync(playerId, quantity);
            
            if (consumed)
            {
                // Critical seviye kontrolü yap
                await CheckCriticalAmmoLevelAsync(playerId);
            }
            
            return consumed;
        }

        #endregion

        #region Bulk Operations

        /// <summary>
        /// Birden fazla gülle tipini toplu günceller (quest rewards, loot drops)
        /// </summary>
        public async Task OnMultipleCannonballsReceivedAsync(Guid playerId, Dictionary<int, int> cannonballUpdates)
        {
            try
            {
                foreach (var update in cannonballUpdates)
                {
                    await UpdateCannonballInventoryQuantityAsync(playerId, update.Key, update.Value);
                }

                _logger.LogInformation("📦 Multiple cannonballs updated: PlayerId={PlayerId}, Updates={Count}",
                    playerId, cannonballUpdates.Count);

                // Bulk operations sonrası DB sync
                await SyncInventoryToDbAsync(playerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling multiple cannonball updates: PlayerId={PlayerId}", playerId);
            }
        }

        /// <summary>
        /// Tüm inventory'yi Redis'ten force reload eder (DB değişikliklerinden sonra)
        /// </summary>
        public async Task ForceReloadInventoryAsync(Guid playerId)
        {
            try
            {
                // Redis cache'i temizle
                var inventoryKey = RedisKeyManager.GetPlayerCannonballInventoryKey(playerId);
                var activeKey = RedisKeyManager.GetPlayerActiveCannonballKey(playerId);
                
                await _redisManager.DeleteAsync(new[] { inventoryKey, activeKey });

                // DB'den fresh data yükle
                await GetPlayerCannonballInventoryAsync(playerId); // Bu cache'e yükleyecek
                await GetActiveCannonballAsync(playerId); // Bu da cache'e yükleyecek

                _logger.LogInformation("🔄 Inventory force reloaded from DB: PlayerId={PlayerId}", playerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error force reloading inventory: PlayerId={PlayerId}", playerId);
            }
        }

        #endregion
    }

    #region Data Models

    public class ActiveCannonballData
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    public class CannonballInventoryItem
    {
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    #endregion
}