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
    private volatile bool _isDirty = false;

    public Cache(ILocalCache localCache, string cacheName, bool noExpiry = false)
    {
        _localCache = localCache;
        _cacheName = cacheName;
        _noExpiry = noExpiry;
        // FIX: Do NOT use Task.Run — LoadFromDiskAsync is pure I/O, not CPU work.
        // Task.Run wastes a thread pool thread with zero benefit for async I/O.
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
            // Disk read failure is non-fatal — cache simply starts empty and refills from API
            Debug.WriteLine($"Movieverse: Cache load failed for '{_cacheName}': {ex.Message}");
        }
    }

    public async Task<T> GetOrCreateAsync(string key, Func<Task<T>> createItem)
    {
        // Ensure disk data is loaded before we check the in-memory dictionary
        await _initTask.ConfigureAwait(false);

        if (_cache.TryGetValue(key, out var entry) && !IsExpired(entry))
        {
            Debug.WriteLine($"Movieverse: Cache HIT  [{_cacheName}] key={key}");
            return entry.Data;
        }

        Debug.WriteLine($"Movieverse: Cache MISS [{_cacheName}] key={key} — fetching from API");

        // FIX: No Task.Run wrapper here. createItem is already async I/O (TMDB API call).
        // Wrapping it in Task.Run only wastes a thread pool slot.
        var newValue = await createItem().ConfigureAwait(false);

        _cache[key] = new CacheItem<T>
        {
            Data = newValue,
            TimeAdded = DateTime.UtcNow
        };

        _isDirty = true;

        // Fire-and-forget background save — UI never waits for disk writes
        _ = BackgroundSaveAsync();

        return newValue;
    }

    /// <summary>
    /// Directly inserts or overwrites a cache entry without calling the API.
    /// Useful for pre-warming the cache after a manual refresh.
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
    /// Removes a single entry. Useful for targeted invalidation (e.g. after user
    /// changes region/language settings).
    /// </summary>
    public async Task InvalidateAsync(string key)
    {
        await _initTask.ConfigureAwait(false);
        if (_cache.TryRemove(key, out _))
        {
            _isDirty = true;
            _ = BackgroundSaveAsync();
        }
    }

    /// <summary>
    /// Clears all in-memory entries and overwrites the persisted file with an
    /// empty dictionary. ILocalCache has no DeleteAsync, so we overwrite instead.
    /// Call this on a forced full refresh or settings change.
    /// </summary>
    public async Task ClearAsync()
    {
        await _initTask.ConfigureAwait(false);
        _cache.Clear();
        _isDirty = false;
        try
        {
            await _localCache.SetAsync(_cacheName, "{}").ConfigureAwait(false);
        }
        catch { /* best-effort clear */ }
    }

    private bool IsExpired(CacheItem<T> item) =>
        !_noExpiry && DateTime.UtcNow - item.TimeAdded > TimeSpan.FromHours(24);

    private async Task BackgroundSaveAsync()
    {
        if (!_isDirty) return;

        // Debounce: wait 2 seconds to batch rapid successive writes (e.g. 12 API results
        // arriving at once) into a single disk write instead of 12 separate ones.
        await Task.Delay(2000).ConfigureAwait(false);

        await _saveLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_isDirty) return; // Another save already flushed while we were waiting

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