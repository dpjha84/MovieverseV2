using System.Collections.Concurrent;
using System.Text.Json;
using System.Diagnostics;

namespace Movieverse.Caching;

public class Cache<T>
{
    private ConcurrentDictionary<string, CacheItem<T>> _cache = new();
    private readonly string _cacheName;
    private readonly bool _noExpiry;
    private readonly ILocalCache _localCache;
    private readonly Task _initTask;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private bool _isDirty = false;

    // Pass the interface in via constructor (Dependency Injection style)
    public Cache(ILocalCache localCache, string cacheName, bool noExpiry = false)
    {
        _localCache = localCache;
        _cacheName = cacheName;
        _noExpiry = noExpiry;

        // Start background load immediately so constructor doesn't block startup
        _initTask = Task.Run(LoadFromDiskAsync);
    }

    private async Task LoadFromDiskAsync()
    {
        try
        {
            var json = await _localCache.GetAsync(_cacheName);
            if (!string.IsNullOrWhiteSpace(json))
            {
                // .NET 10: System.Text.Json is significantly faster than Newtonsoft on Android
                var data = JsonSerializer.Deserialize<ConcurrentDictionary<string, CacheItem<T>>>(json);
                if (data != null) _cache = data;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Movieverse: Cache Load Failed for {_cacheName}: {ex.Message}");
        }
    }

    public async Task<T> GetOrCreateAsync(string key, Func<Task<T>> createItem)
    {
        // Ensures disk data is loaded before we check the dictionary
        await _initTask;

        if (_cache.TryGetValue(key, out var entry) && !IsExpired(entry))
        {
            Debug.WriteLine($"Movieverse: Hit {key} in {_cacheName}");
            return entry.Data;
        }

        // Fetch fresh data from TMDB API
        var newValue = await createItem();
        var cacheEntry = new CacheItem<T>
        {
            Data = newValue,
            TimeAdded = DateTime.UtcNow
        };

        _cache[key] = cacheEntry;
        _isDirty = true;

        // Fire-and-forget save so the UI doesn't wait for disk I/O
        _ = Task.Run(() => BackgroundSaveAsync());

        return newValue;
    }

    private bool IsExpired(CacheItem<T> item) =>
        !_noExpiry && DateTime.UtcNow.Subtract(item.TimeAdded) > TimeSpan.FromHours(24);

    private async Task BackgroundSaveAsync()
    {
        if (!_isDirty) return;

        // Basic "Debounce": wait 2 seconds to see if more items are added 
        // (prevents saving 20 times for 20 movies)
        await Task.Delay(2000);

        await _saveLock.WaitAsync();
        try
        {
            if (!_isDirty) return;

            var json = JsonSerializer.Serialize(_cache);
            await _localCache.SetAsync(_cacheName, json);
            _isDirty = false;
        }
        finally
        {
            _saveLock.Release();
        }
    }
}
