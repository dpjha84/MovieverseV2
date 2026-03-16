using System.Collections.Concurrent;
using System.Diagnostics;
using Newtonsoft.Json;

namespace Movieverse.Caching;

public class Cache<T>
{
    private static ConcurrentDictionary<string, CacheItem<T>> _cache = new();
    private readonly string _cacheName;
    private const bool cachingEnabled = true;
    private readonly bool _noExpiry;

    public Cache(CacheType cacheType, bool noExpiry = false) : this(cacheType.ToString(), noExpiry)
    {
    }

    public Cache(string cacheName, bool noExpiry = false)
    {
        _cacheName = cacheName;
        _noExpiry = noExpiry;
        var cacheInDisk = LocalCache.Instance.Get(cacheName);
        if (cachingEnabled && !string.IsNullOrWhiteSpace(cacheInDisk))
        {
            try
            {
                _cache = JsonConvert.DeserializeObject<ConcurrentDictionary<string, CacheItem<T>>>(
                    cacheInDisk,
                    new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    }) ?? new ConcurrentDictionary<string, CacheItem<T>>();
            }
            catch
            {
                // ignored
            }
        }
    }

    public async Task<T> GetOrCreateAsync(string key, Func<Task<T>> createItem)
    {
        if (!cachingEnabled ||
            !_cache.TryGetValue(key, out var cacheEntry) ||
            (!_noExpiry && DateTime.UtcNow.Subtract(cacheEntry.TimeAdded) > TimeSpan.FromHours(24)))
        {
            cacheEntry = new CacheItem<T>
            {
                Data = await createItem(),
                TimeAdded = DateTime.UtcNow
            };
            Debug.WriteLine($"MovieBuddy: From source. Key: {key}, cache: {_cacheName}");
            _cache.AddOrUpdate(key, cacheEntry, (_, _) => cacheEntry);
            //var cacheData = JsonSerializer.Serialize(_cache);

            var data2 = JsonConvert.SerializeObject(_cache);

            LocalCache.Instance.Set(_cacheName, data2);
        }
        Debug.WriteLine($"MovieBuddy: From cache. Key: {key}, cache: {_cacheName}");
        return cacheEntry.Data;
    }
}