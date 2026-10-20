using System.Collections.Concurrent;
using System.Text.Json;
using System.Diagnostics;

namespace Movieverse.Caching;

public class Cache<T>
{
    private ConcurrentDictionary<string, CacheItem<T>> _cache = new();
    private readonly ConcurrentDictionary<string, Lazy<Task<T>>> _pendingLoads = new();
    private readonly string _cacheName;
    private readonly bool _noExpiry;
    private readonly int _expiryHours;
    private readonly ILocalCache _localCache;
    private readonly Task _initTask;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private volatile bool _isDirty = false;

    /// <param name="localCache">Injected disk storage.</param>
    /// <param name="cacheName">Unique key used for disk persistence.</param>
    /// <param name="noExpiry">If true, cached entries never expire.</param>
    /// <param name="expiryHours">
    ///   How many hours before a cache entry is considered stale.
    ///   Defaults to 24. Ignored when noExpiry is true.
    ///   Use a higher value (e.g. 168 = 7 days) for data that changes slowly,
    ///   such as watch provider availability.
    /// </param>
    public Cache(ILocalCache localCache, string cacheName, bool noExpiry = false, int expiryHours = 24)
    {
        _localCache = localCache;
        _cacheName = cacheName;
        _noExpiry = noExpiry;
        _expiryHours = expiryHours;

        // Async I/O — no Task.Run needed
        _initTask = LoadFromDiskAsync();
    }

    private async Task LoadFromDiskAsync()
    {
        try
        {
            var json = await _localCache.GetAsync(_cacheName).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var data = JsonSerializer.Deserialize<ConcurrentDictionary<string, CacheItem<T>>>(json);
                if (data != null)
                    _cache = data;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Movieverse: Cache load failed for '{_cacheName}': {ex.Message}");
        }
    }

    public async Task<T> GetOrCreateAsync(string key, Func<Task<T>> createItem)
    {
        await _initTask.ConfigureAwait(false);

        if (_cache.TryGetValue(key, out var entry) && !IsExpired(entry))
        {
            Debug.WriteLine($"Movieverse: Cache HIT  [{_cacheName}] key={key}");
            return entry.Data;
        }

        var pendingLoad = _pendingLoads.GetOrAdd(
            key,
            _ => new Lazy<Task<T>>(
                () => CreateAndCacheAsync(key, createItem),
                LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return await pendingLoad.Value.ConfigureAwait(false);
        }
        finally
        {
            ((ICollection<KeyValuePair<string, Lazy<Task<T>>>>)_pendingLoads)
                .Remove(new KeyValuePair<string, Lazy<Task<T>>>(key, pendingLoad));
        }
    }

    private async Task<T> CreateAndCacheAsync(string key, Func<Task<T>> createItem)
    {
        Debug.WriteLine($"Movieverse: Cache MISS [{_cacheName}] key={key} — fetching");
        var newValue = await createItem().ConfigureAwait(false);
        _cache[key] = new CacheItem<T>
        {
            Data = newValue,
            TimeAdded = DateTime.UtcNow
        };

        _isDirty = true;
        _ = BackgroundSaveAsync();
        return newValue;
    }

    /// <summary>
    /// Directly stores a value without going through createItem.
    /// Used by EnrichmentService to write enriched data after background processing.
    /// </summary>
    public async Task SetAsync(string key, T value)
    {
        await _initTask.ConfigureAwait(false);

        _cache[key] = new CacheItem<T>
        {
            Data = value,
            TimeAdded = DateTime.UtcNow
        };

        _isDirty = true;
        _ = BackgroundSaveAsync();
    }

    /// <summary>
    /// Returns the cached value if it exists and is not expired, otherwise null/default.
    /// Used by EnrichmentService to read cached enrichment data on startup.
    /// </summary>
    public async Task<T> TryGetAsync(string key)
    {
        await _initTask.ConfigureAwait(false);

        if (_cache.TryGetValue(key, out var entry) && !IsExpired(entry))
            return entry.Data;

        return default;
    }

    public async Task InvalidateAsync(string key)
    {
        await _initTask.ConfigureAwait(false);
        if (_cache.TryRemove(key, out _))
        {
            _isDirty = true;
            _ = BackgroundSaveAsync();
        }
    }

    public async Task ClearAsync()
    {
        await _initTask.ConfigureAwait(false);
        _cache.Clear();
        _isDirty = false;
        try { await _localCache.SetAsync(_cacheName, "{}").ConfigureAwait(false); }
        catch { /* best-effort */ }
    }

    // Uses _expiryHours instead of hardcoded 24
    private bool IsExpired(CacheItem<T> item) =>
        !_noExpiry && DateTime.UtcNow - item.TimeAdded > TimeSpan.FromHours(_expiryHours);

    private async Task BackgroundSaveAsync()
    {
        if (!_isDirty) return;

        // Debounce — batch rapid successive writes into one disk write
        await Task.Delay(2000).ConfigureAwait(false);

        await _saveLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_isDirty) return;

            var json = JsonSerializer.Serialize(_cache);
            await _localCache.SetAsync(_cacheName, json).ConfigureAwait(false);
            _isDirty = false;

            Debug.WriteLine($"Movieverse: Cache saved [{_cacheName}]");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Movieverse: Cache save failed for '{_cacheName}': {ex.Message}");
        }
        finally
        {
            _saveLock.Release();
        }
    }
}