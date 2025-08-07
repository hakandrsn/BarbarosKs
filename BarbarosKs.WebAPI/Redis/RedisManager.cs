using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace BarbarosKs.WebAPI.Redis
{
    /// <summary>
    /// MMO oyunu için merkezi Redis yönetim sistemi
    /// Tüm Redis operasyonlarını optimize edilmiş şekilde yönetir
    /// </summary>
    public class RedisManager : IDisposable
    {
        private readonly ILogger<RedisManager> _logger;
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _database;
        private readonly ISubscriber _subscriber;

        // Performance optimizations
        private readonly ConcurrentDictionary<string, DateTime> _lastAccess = new();
        private readonly ConcurrentDictionary<string, object> _memoryCache = new();
        private readonly Timer _cleanupTimer;

        // Configuration
        private readonly TimeSpan _defaultExpiry = TimeSpan.FromHours(24);
        private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(5);
        private readonly int _maxCacheSize = 10000;

        public RedisManager(ILogger<RedisManager> logger, IConnectionMultiplexer redis)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _redis = redis ?? throw new ArgumentNullException(nameof(redis));
            _database = _redis.GetDatabase();
            _subscriber = _redis.GetSubscriber();

            // Memory cache cleanup timer
            _cleanupTimer = new Timer(CleanupMemoryCache, null, 
                TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));

            _logger.LogInformation("✅ RedisManager initialized successfully");
        }

        #region Core Operations

        /// <summary>
        /// Redis'e veri kaydetme (generic)
        /// </summary>
        public async Task<bool> SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                var result = await _database.StringSetAsync(key, json, expiry ?? _defaultExpiry);

                if (result)
                {
                    // Memory cache'e de ekle
                    UpdateMemoryCache(key, value);
                    _logger.LogDebug("✅ Redis SET successful: {Key}", key);
                }
                else
                {
                    _logger.LogWarning("❌ Redis SET failed: {Key}", key);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET error: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Redis'ten veri alma (generic)
        /// </summary>
        public async Task<T?> GetAsync<T>(string key) where T : class
        {
            try
            {
                // Memory cache kontrolü
                if (_memoryCache.TryGetValue(key, out var cached) && cached is T cachedValue)
                {
                    _lastAccess[key] = DateTime.UtcNow;
                    _logger.LogDebug("💾 Memory cache HIT: {Key}", key);
                    return cachedValue;
                }

                // Redis'ten al
                var value = await _database.StringGetAsync(key);
                if (!value.HasValue)
                {
                    _logger.LogDebug("❌ Redis MISS: {Key}", key);
                    return null;
                }

                var result = JsonSerializer.Deserialize<T>(value);
                if (result != null)
                {
                    UpdateMemoryCache(key, result);
                    _logger.LogDebug("✅ Redis HIT: {Key}", key);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis GET error: {Key}", key);
                return null;
            }
        }

        /// <summary>
        /// Redis'ten veri silme
        /// </summary>
        public async Task<bool> DeleteAsync(string key)
        {
            try
            {
                var result = await _database.KeyDeleteAsync(key);
                
                // Memory cache'ten de sil
                _memoryCache.TryRemove(key, out _);
                _lastAccess.TryRemove(key, out _);

                if (result)
                {
                    _logger.LogDebug("✅ Redis DELETE successful: {Key}", key);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis DELETE error: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Multiple key'leri silme
        /// </summary>
        public async Task<long> DeleteAsync(string[] keys)
        {
            try
            {
                var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
                var result = await _database.KeyDeleteAsync(redisKeys);

                // Memory cache'ten de sil
                foreach (var key in keys)
                {
                    _memoryCache.TryRemove(key, out _);
                    _lastAccess.TryRemove(key, out _);
                }

                _logger.LogDebug("✅ Redis BULK DELETE: {Count}/{Total} keys deleted", result, keys.Length);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis BULK DELETE error for {Count} keys", keys.Length);
                return 0;
            }
        }

        /// <summary>
        /// Key'in var olup olmadığını kontrol etme
        /// </summary>
        public async Task<bool> ExistsAsync(string key)
        {
            try
            {
                // Memory cache kontrolü
                if (_memoryCache.ContainsKey(key))
                {
                    return true;
                }

                return await _database.KeyExistsAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis EXISTS error: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Key'in TTL'ini alma
        /// </summary>
        public async Task<TimeSpan?> GetTTLAsync(string key)
        {
            try
            {
                return await _database.KeyTimeToLiveAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis TTL error: {Key}", key);
                return null;
            }
        }

        /// <summary>
        /// Key'e yeni TTL ayarlama
        /// </summary>
        public async Task<bool> SetTTLAsync(string key, TimeSpan expiry)
        {
            try
            {
                return await _database.KeyExpireAsync(key, expiry);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET TTL error: {Key}", key);
                return false;
            }
        }

        #endregion

        #region Set Operations
        
        /// <summary>
        /// Set'e element ekleme
        /// </summary>
        public async Task<bool> AddToSetAsync<T>(string key, T value)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                var result = await _database.SetAddAsync(key, json);
                
                if (result)
                {
                    _logger.LogDebug("✅ Redis SET ADD: {Key}", key);
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET ADD error: {Key}", key);
                return false;
            }
        }
        
        /// <summary>
        /// Set'ten element silme
        /// </summary>
        public async Task<bool> RemoveFromSetAsync<T>(string key, T value)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                var result = await _database.SetRemoveAsync(key, json);
                
                if (result)
                {
                    _logger.LogDebug("✅ Redis SET REMOVE: {Key}", key);
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET REMOVE error: {Key}", key);
                return false;
            }
        }
        
        /// <summary>
        /// Set'teki tüm elementleri getirme
        /// </summary>
        public async Task<List<T>?> GetSetMembersAsync<T>(string key)
        {
            try
            {
                var values = await _database.SetMembersAsync(key);
                var result = new List<T>();
                
                foreach (var value in values)
                {
                    if (value.HasValue)
                    {
                        try
                        {
                            var item = JsonSerializer.Deserialize<T>(value);
                            if (item != null)
                            {
                                result.Add(item);
                            }
                        }
                        catch (JsonException ex)
                        {
                            _logger.LogWarning(ex, "⚠️ Redis SET DESERIALIZE error for item: {Key}", key);
                        }
                    }
                }
                
                _logger.LogDebug("✅ Redis SET GET: {Key} ({Count} items)", key, result.Count);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET GET error: {Key}", key);
                return null;
            }
        }
        
        /// <summary>
        /// Set'te element var mı kontrol etme
        /// </summary>
        public async Task<bool> IsInSetAsync<T>(string key, T value)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                var result = await _database.SetContainsAsync(key, json);
                
                _logger.LogDebug("✅ Redis SET CONTAINS: {Key} = {Result}", key, result);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET CONTAINS error: {Key}", key);
                return false;
            }
        }
        
        /// <summary>
        /// Set'teki element sayısını getirme
        /// </summary>
        public async Task<long> GetSetCountAsync(string key)
        {
            try
            {
                var result = await _database.SetLengthAsync(key);
                _logger.LogDebug("✅ Redis SET COUNT: {Key} = {Count}", key, result);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET COUNT error: {Key}", key);
                return 0;
            }
        }
        
        #endregion

        #region List Operations

        /// <summary>
        /// List'e eleman ekleme
        /// </summary>
        public async Task<long> ListPushAsync<T>(string key, T value, bool toLeft = true)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                var result = toLeft 
                    ? await _database.ListLeftPushAsync(key, json)
                    : await _database.ListRightPushAsync(key, json);

                _logger.LogDebug("✅ Redis LIST PUSH: {Key}, Length: {Length}", key, result);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis LIST PUSH error: {Key}", key);
                return 0;
            }
        }

        /// <summary>
        /// List'ten eleman alma
        /// </summary>
        public async Task<T?> ListPopAsync<T>(string key, bool fromLeft = true) where T : class
        {
            try
            {
                var value = fromLeft 
                    ? await _database.ListLeftPopAsync(key)
                    : await _database.ListRightPopAsync(key);

                if (!value.HasValue)
                {
                    return null;
                }

                return JsonSerializer.Deserialize<T>(value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis LIST POP error: {Key}", key);
                return null;
            }
        }

        /// <summary>
        /// List'in tüm elemanlarını alma
        /// </summary>
        public async Task<List<T>> ListGetAllAsync<T>(string key) where T : class
        {
            try
            {
                var values = await _database.ListRangeAsync(key);
                var result = new List<T>();

                foreach (var value in values)
                {
                    if (value.HasValue)
                    {
                        var item = JsonSerializer.Deserialize<T>(value);
                        if (item != null)
                        {
                            result.Add(item);
                        }
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis LIST GET ALL error: {Key}", key);
                return new List<T>();
            }
        }

        #endregion

        #region Set Operations

        /// <summary>
        /// Set'e eleman ekleme
        /// </summary>
        public async Task<bool> SetAddAsync<T>(string key, T value)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                return await _database.SetAddAsync(key, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET ADD error: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Set'ten eleman silme
        /// </summary>
        public async Task<bool> SetRemoveAsync<T>(string key, T value)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                return await _database.SetRemoveAsync(key, json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET REMOVE error: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Set'in tüm elemanlarını alma
        /// </summary>
        public async Task<HashSet<T>> SetGetAllAsync<T>(string key) where T : class
        {
            try
            {
                var values = await _database.SetMembersAsync(key);
                var result = new HashSet<T>();

                foreach (var value in values)
                {
                    if (value.HasValue)
                    {
                        var item = JsonSerializer.Deserialize<T>(value);
                        if (item != null)
                        {
                            result.Add(item);
                        }
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET GET ALL error: {Key}", key);
                return new HashSet<T>();
            }
        }

        #endregion

        #region Pub/Sub Operations

        /// <summary>
        /// Channel'a mesaj yayınlama
        /// </summary>
        public async Task<long> PublishAsync<T>(string channel, T message)
        {
            try
            {
                var json = JsonSerializer.Serialize(message);
                var result = await _subscriber.PublishAsync(channel, json);

                _logger.LogDebug("✅ Redis PUBLISH: {Channel}, Subscribers: {Count}", channel, result);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis PUBLISH error: {Channel}", channel);
                return 0;
            }
        }

        /// <summary>
        /// Channel'a abone olma
        /// </summary>
        public async Task SubscribeAsync<T>(string channel, Func<T, Task> handler) where T : class
        {
            try
            {
                await _subscriber.SubscribeAsync(channel, async (ch, message) =>
                {
                    try
                    {
                        if (message.HasValue)
                        {
                            var data = JsonSerializer.Deserialize<T>(message);
                            if (data != null)
                            {
                                await handler(data);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ Redis SUBSCRIBE handler error: {Channel}", channel);
                    }
                });

                _logger.LogInformation("✅ Redis SUBSCRIBE: {Channel}", channel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SUBSCRIBE error: {Channel}", channel);
            }
        }

        #endregion

        #region Batch Operations

        /// <summary>
        /// Batch set operasyonu
        /// </summary>
        public async Task<bool> SetMultipleAsync<T>(Dictionary<string, T> keyValuePairs, TimeSpan? expiry = null)
        {
            try
            {
                var batch = _database.CreateBatch();
                var tasks = new List<Task>();

                foreach (var kvp in keyValuePairs)
                {
                    var json = JsonSerializer.Serialize(kvp.Value);
                    tasks.Add(batch.StringSetAsync(kvp.Key, json, expiry ?? _defaultExpiry));
                }

                batch.Execute();
                await Task.WhenAll(tasks);

                // Memory cache'e de ekle
                foreach (var kvp in keyValuePairs)
                {
                    UpdateMemoryCache(kvp.Key, kvp.Value);
                }

                _logger.LogDebug("✅ Redis BATCH SET: {Count} keys", keyValuePairs.Count);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis BATCH SET error: {Count} keys", keyValuePairs.Count);
                return false;
            }
        }

        /// <summary>
        /// Batch get operasyonu
        /// </summary>
        public async Task<Dictionary<string, T?>> GetMultipleAsync<T>(string[] keys) where T : class
        {
            try
            {
                var result = new Dictionary<string, T?>();
                var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
                var values = await _database.StringGetAsync(redisKeys);

                for (int i = 0; i < keys.Length; i++)
                {
                    var key = keys[i];
                    var value = values[i];

                    if (value.HasValue)
                    {
                        var obj = JsonSerializer.Deserialize<T>(value);
                        result[key] = obj;
                        
                        if (obj != null)
                        {
                            UpdateMemoryCache(key, obj);
                        }
                    }
                    else
                    {
                        result[key] = null;
                    }
                }

                _logger.LogDebug("✅ Redis BATCH GET: {Found}/{Total} keys", 
                    result.Values.Count(v => v != null), keys.Length);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis BATCH GET error: {Count} keys", keys.Length);
                return new Dictionary<string, T?>();
            }
        }

        #endregion

        #region Memory Cache Management

        private void UpdateMemoryCache(string key, object value)
        {
            if (_memoryCache.Count >= _maxCacheSize)
            {
                // LRU eviction
                var oldestKey = _lastAccess.OrderBy(kvp => kvp.Value).FirstOrDefault().Key;
                if (!string.IsNullOrEmpty(oldestKey))
                {
                    _memoryCache.TryRemove(oldestKey, out _);
                    _lastAccess.TryRemove(oldestKey, out _);
                }
            }

            _memoryCache.AddOrUpdate(key, value, (k, v) => value);
            _lastAccess[key] = DateTime.UtcNow;
        }

        private void CleanupMemoryCache(object? state)
        {
            try
            {
                var cutoff = DateTime.UtcNow - _cacheExpiry;
                var expiredKeys = _lastAccess
                    .Where(kvp => kvp.Value < cutoff)
                    .Select(kvp => kvp.Key)
                    .ToList();

                foreach (var key in expiredKeys)
                {
                    _memoryCache.TryRemove(key, out _);
                    _lastAccess.TryRemove(key, out _);
                }

                if (expiredKeys.Any())
                {
                    _logger.LogDebug("🧹 Memory cache cleanup: {Count} keys removed", expiredKeys.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Memory cache cleanup error");
            }
        }

        #endregion
        
        #region Core String Operations (YENİ VE GÜNCELLENMİŞ)

        /// <summary>
        /// Redis'e ham string veri kaydeder (JSON serileştirme yapmaz).
        /// </summary>
        public async Task<bool> SetStringAsync(string key, string value, TimeSpan? expiry = null)
        {
            try
            {
                var result = await _database.StringSetAsync(key, value, expiry ?? _defaultExpiry);
                if (result) _logger.LogDebug("✅ Redis SET STRING successful: {Key}", key);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis SET STRING error: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Redis'ten ham string veri alır (JSON deserialize etmez).
        /// </summary>
        public async Task<string?> GetStringAsync(string key)
        {
            try
            {
                var value = await _database.StringGetAsync(key);
                if (!value.HasValue)
                {
                    _logger.LogDebug("❌ Redis MISS (String): {Key}", key);
                    return null;
                }
                _logger.LogDebug("✅ Redis HIT (String): {Key}", key);
                return value.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis GET STRING error: {Key}", key);
                return null;
            }
        }

        #endregion

        #region Statistics and Monitoring

        /// <summary>
        /// Redis bağlantı durumunu kontrol etme
        /// </summary>
        public bool IsConnected => _redis.IsConnected;

        /// <summary>
        /// Memory cache istatistikleri
        /// </summary>
        public (int Count, int MaxSize, double HitRatio) GetCacheStats()
        {
            // Bu basit bir örnek, gerçek hit ratio hesabı için ayrı counter'lar gerekli
            return (_memoryCache.Count, _maxCacheSize, 0.0);
        }

        /// <summary>
        /// Redis sunucu bilgilerini alma
        /// </summary>
        public async Task<Dictionary<string, string>> GetServerInfoAsync()
        {
            try
            {
                var server = _redis.GetServer(_redis.GetEndPoints().First());
                var info = await server.InfoAsync();
                
                // InfoAsync döndürdüğü format: IGrouping<string, KeyValuePair<string, string>>[]
                var result = new Dictionary<string, string>();
                
                foreach (var group in info)
                {
                    foreach (var item in group)
                    {
                        result[item.Key] = item.Value;
                    }
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis server info error");
                return new Dictionary<string, string>();
            }
        }

        /// <summary>
        /// Pattern'e göre key'leri bulur
        /// </summary>
        public async Task<List<string>> GetKeysAsync(string pattern)
        {
            try
            {
                var server = _redis.GetServer(_redis.GetEndPoints().First());
                var keys = server.Keys(pattern: pattern).ToList();
                return keys.Select(k => k.ToString()).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting keys with pattern: {Pattern}", pattern);
                return new List<string>();
            }
        }

        /// <summary>
        /// Key'in TTL'sini getirir
        /// </summary>
        public async Task<TimeSpan?> GetTtlAsync(string key)
        {
            try
            {
                return await _database.KeyTimeToLiveAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting TTL for key: {Key}", key);
                return null;
            }
        }

        /// <summary>
        /// Key'in memory kullanımını getirir (bytes)
        /// </summary>
        public async Task<long?> GetMemoryUsageAsync(string key)
        {
            try
            {
                var result = await _database.ExecuteAsync("MEMORY", "USAGE", key);
                return result.IsNull ? null : (long)result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting memory usage for key: {Key}", key);
                return null;
            }
        }

        #endregion
        
        /// <summary>
        /// Creates a Redis batch/transaction to execute multiple commands atomically.
        /// </summary>
        public IBatch CreateBatch() => _database.CreateBatch();
        
        #region Hash Operations

        /// <summary>
        /// Bir Hash içerisindeki belirli bir alanı (field) ayarlar.
        /// </summary>
        public async Task<bool> HashSetAsync<T>(string key, string field, T value)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                await _database.HashSetAsync(key, field, json);
                _logger.LogDebug("✅ Redis HASH SET: Key={Key}, Field={Field}", key, field);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis HASH SET error: Key={Key}, Field={Field}", key, field);
                return false;
            }
        }

        /// <summary>
        /// Bir Hash içerisine birden çok alanı (field) toplu olarak ayarlar.
        /// </summary>
        public async Task<bool> HashSetAsync(string key, HashEntry[] hashEntries)
        {
            try
            {
                await _database.HashSetAsync(key, hashEntries);
                _logger.LogDebug("✅ Redis HASH BATCH SET: Key={Key}, Count={Count}", key, hashEntries.Length);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis HASH BATCH SET error: Key={Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Bir Hash içerisindeki belirli bir alanın değerini getirir.
        /// </summary>
        public async Task<T?> HashGetAsync<T>(string key, string field) where T : class
        {
            try
            {
                var value = await _database.HashGetAsync(key, field);
                if (!value.HasValue) return null;
                return JsonSerializer.Deserialize<T>(value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis HASH GET error: Key={Key}, Field={Field}", key, field);
                return null;
            }
        }
        
        /// <summary>
        /// Bir Hash içerisindeki belirli bir alanın değerini long olarak getirir. (YENİ EKLENDİ)
        /// </summary>
        public async Task<long?> HashGetLongAsync(string key, string field)
        {
            try
            {
                var value = await _database.HashGetAsync(key, field);
                if (value.TryParse(out long result))
                {
                    return result;
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis HASH GET (long) error: Key={Key}, Field={Field}", key, field);
                return null;
            }
        }
        
        /// <summary>
        /// Bir Hash içerisindeki tüm alanları ve değerlerini getirir.
        /// </summary>
        public async Task<HashEntry[]> HashGetAllAsync(string key)
        {
            try
            {
                return await _database.HashGetAllAsync(key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis HASH GET ALL error: Key={Key}", key);
                return Array.Empty<HashEntry>();
            }
        }

        /// <summary>
        /// Bir Hash alanındaki sayısal değeri atomik olarak artırır veya azaltır.
        /// </summary>
        public async Task<long> HashIncrementAsync(string key, string field, long value = 1)
        {
            try
            {
                return await _database.HashIncrementAsync(key, field, value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Redis HASH INCR error: Key={Key}, Field={Field}", key, field);
                return 0;
            }
        }

        #endregion


        public void Dispose()
        {
            _cleanupTimer?.Dispose();
            _redis?.Dispose();
            _logger.LogInformation("🔄 RedisManager disposed");
        }
    }
} 