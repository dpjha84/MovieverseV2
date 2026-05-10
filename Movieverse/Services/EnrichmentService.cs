using Movieverse.Caching;
using Movieverse.Models;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;
using TMDbLib.Objects.General;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.Services;

/// <summary>
/// Background enrichment pipeline.
///
/// ── Flow ─────────────────────────────────────────────────────────────────
///
///   SECOND LAUNCH (cache warm):
///     StampFromCacheAsync() reads a cached WatchableVisualMedia snapshot
///     per item and calls StampEnrichmentFields() to copy enrichment fields
///     onto the live object — provider badges appear instantly, no API calls.
///     Enqueue() skips already-enriched items (IsWatchable == true).
///
///   FIRST LAUNCH (cold cache):
///     StampFromCacheAsync() — cache miss, nothing stamped.
///     Enqueue() queues items for background processing.
///     EnrichItemAsync() fetches provider data from the already-cached
///     Movie/TvShow object (cache hit), stamps the live item, and persists
///     a WatchableVisualMedia snapshot to disk for next launch.
///
/// ── Extending with new fields ─────────────────────────────────────────────
///   1. Add property to WatchableVisualMedia
///   2. Add property to StampEnrichmentFields() — copy cached → live
///   3. Add property to SnapshotEnrichmentFields() — copy live → cache
///   4. Populate in EnrichItemAsync() from whatever API provides the data
///
///   StampFromCacheAsync, Enqueue, ProcessAsync — never need changing.
/// ─────────────────────────────────────────────────────────────────────────
/// </summary>
public class EnrichmentService
{
    private readonly TmdbService _tmdbService;
    private readonly StorageService _storageService;
    private readonly ISettingsService _settingsService;
    private readonly CacheRepo _cacheRepo;

    private readonly SemaphoreSlim _throttle = new(1, 1);
    private readonly ConcurrentDictionary<int, bool> _queuedThisSession = new();

    public EnrichmentService(
        TmdbService tmdbService,
        StorageService storageService,
        ISettingsService settingsService,
        CacheRepo cacheRepo)
    {
        _tmdbService = tmdbService;
        _storageService = storageService;
        _settingsService = settingsService;
        _cacheRepo = cacheRepo;
    }

    // ── Step 1: Stamp from persisted cache ───────────────────────────────────

    /// <summary>
    /// Reads a cached WatchableVisualMedia snapshot per item and stamps
    /// enrichment fields onto the live object.
    ///
    /// On second launch: provider badges appear on first render, no API calls.
    /// On first launch: cache miss for all items — Enqueue() fills the cache.
    ///
    /// Call before rendering each section so enriched items display immediately.
    /// </summary>
    public async Task StampFromCacheAsync(IEnumerable<WatchableVisualMedia> items)
    {
        if (items == null) return;

        foreach (var item in items)
        {
            try
            {
                var cached = await _cacheRepo.EnrichedMedia
                    .TryGetAsync(EnrichmentKey(item.Id, item.MediaType))
                    .ConfigureAwait(false);

                if (cached == null) continue;

                // Single method call — never changes when new fields are added
                StampEnrichmentFields(source: cached, target: item);
            }
            catch
            {
                // Never block UI for a cache read failure
            }
        }
    }

    // ── Step 2: Enqueue for background enrichment ─────────────────────────────

    /// <summary>
    /// Queues items for background enrichment.
    /// Skips items already enriched (from cache) or already queued this session.
    /// Returns immediately — processing is fire-and-forget.
    /// </summary>
    public void Enqueue(IEnumerable<WatchableVisualMedia> items)
    {
        if (items == null) return;

        var toProcess = items
            .Where(x => x.MediaType == MediaType.Movie || x.MediaType == MediaType.Tv)
            .Where(x => !x.IsWatchable)                         // skip already enriched from cache
            .Where(x => !_queuedThisSession.ContainsKey(x.Id))  // skip already queued this session
            .ToList();

        if (!toProcess.Any()) return;

        Debug.WriteLine($"Movieverse: EnrichmentService queuing {toProcess.Count} items");
        _ = Task.Run(() => ProcessAsync(toProcess));
    }

    // ── Watchlist state ───────────────────────────────────────────────────────

    /// <summary>
    /// Stamps IsOnWatchlist and IsOnHistory using StorageService in-memory HashSets.
    /// O(1) per item — no I/O, no API calls.
    /// Call after StorageService.Init() completes.
    /// </summary>
    public void StampWatchlistState(
        IEnumerable<WatchableVisualMedia> items,
        MediaType mediaType = MediaType.Movie)
    {
        if (items == null) return;

        var watchlistIds = _storageService.GetWatchlistIds(mediaType);
        var historyIds = _storageService.GetHistoryIds(mediaType);

        foreach (var item in items)
        {
            item.IsOnWatchlist = watchlistIds.Contains(item.Id);
            item.IsOnHistory = historyIds.Contains(item.Id);
        }
    }

    public void UpdateWatchlistState(WatchableVisualMedia item, bool isOnWatchlist)
    {
        if (item != null) item.IsOnWatchlist = isOnWatchlist;
    }

    public void UpdateHistoryState(WatchableVisualMedia item, bool isOnHistory)
    {
        if (item != null) item.IsOnHistory = isOnHistory;
    }

    // ── Private: field mapping ────────────────────────────────────────────────

    /// <summary>
    /// Copies enrichment fields from a cached snapshot to a live item.
    ///
    /// ── ADD NEW FIELDS HERE (step 2 of extension guide) ──────────────────
    /// target.MyNewField = source.MyNewField;
    /// ─────────────────────────────────────────────────────────────────────
    /// </summary>
    private static void StampEnrichmentFields(WatchableVisualMedia source, WatchableVisualMedia target)
    {
        target.TopProviderId = source.TopProviderId;
        target.TopProviderName = source.TopProviderName;
        target.TopProviderLogo = source.TopProviderLogo;

        // Add new enrichment fields here:
        // target.ImdbRating    = source.ImdbRating;
        // target.Certification = source.Certification;
    }

    /// <summary>
    /// Creates a minimal WatchableVisualMedia snapshot containing only enrichment
    /// fields for disk persistence. Other fields (Name, Image, Firestore attrs)
    /// are intentionally omitted to keep the cache lightweight.
    ///
    /// ── ADD NEW FIELDS HERE (step 3 of extension guide) ──────────────────
    /// MyNewField = item.MyNewField,
    /// ─────────────────────────────────────────────────────────────────────
    /// </summary>
    private static WatchableVisualMedia SnapshotEnrichmentFields(WatchableVisualMedia item)
    {
        return new WatchableVisualMedia
        {
            Id = item.Id,
            MediaType = item.MediaType,
            TopProviderId = item.TopProviderId,
            TopProviderName = item.TopProviderName,
            TopProviderLogo = item.TopProviderLogo,

            // Add new enrichment fields here:
            // ImdbRating    = item.ImdbRating,
            // Certification = item.Certification,
        };
    }

    // ── Private: background processing ───────────────────────────────────────

    private async Task ProcessAsync(List<WatchableVisualMedia> items)
    {
        var region = _settingsService.RegionCode ?? "IN";

        foreach (var item in items)
        {
            if (!_queuedThisSession.TryAdd(item.Id, true))
                continue;

            await _throttle.WaitAsync();
            try
            {
                await EnrichItemAsync(item, region);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Movieverse: EnrichmentService failed [{item.MediaType}:{item.Id}]: {ex.Message}");
            }
            finally
            {
                _throttle.Release();
                await Task.Delay(150); // ~6 items/sec — within TMDB rate limits
            }
        }
    }

    /// <summary>
    /// Core enrichment logic for a single item.
    ///
    /// ── ADD NEW FIELDS HERE (step 4 of extension guide) ──────────────────
    /// Fetch data from API and assign to item.MyNewField.
    /// SnapshotEnrichmentFields() will pick it up automatically once you
    /// add it there (step 3).
    /// ─────────────────────────────────────────────────────────────────────
    /// </summary>
    private async Task EnrichItemAsync(WatchableVisualMedia item, string region)
    {
        Debug.WriteLine($"Movieverse: EnrichItemAsync [{item.MediaType}:{item.Id}] region={region}");

        List<WatchProviderItem> providers = null;

        if (item.MediaType == MediaType.Movie)
        {
            // Cache hit if PrefetchAsync already ran — no network call
            var movie = await _tmdbService.GetMovieAsync(item.Id).ConfigureAwait(false);

            if (movie?.WatchProviders?.Results == null)
            {
                Debug.WriteLine($"Movieverse: SKIP [{item.Id}] — no WatchProviders on movie");
                return;
            }

            Debug.WriteLine($"Movieverse: [{item.Id}] regions={string.Join(",", movie.WatchProviders.Results.Keys)}");

            if (!movie.WatchProviders.Results.TryGetValue(region, out var wp))
            {
                Debug.WriteLine($"Movieverse: SKIP [{item.Id}] — region '{region}' not found");
                return;
            }

            // Flat-rate (subscription) and free only — no rent/buy
            providers = (wp.FlatRate ?? Enumerable.Empty<WatchProviderItem>())
                .Concat(wp.Free ?? Enumerable.Empty<WatchProviderItem>())
                .OrderBy(p => p.DisplayPriority ?? int.MaxValue)
                .ToList();
        }
        else if (item.MediaType == MediaType.Tv)
        {
            var tv = await _tmdbService.GetTvShow(item.Id).ConfigureAwait(false);

            if (tv?.WatchProviders?.Results == null)
            {
                Debug.WriteLine($"Movieverse: SKIP [{item.Id}] — no WatchProviders on TV show");
                return;
            }

            Debug.WriteLine($"Movieverse: [{item.Id}] regions={string.Join(",", tv.WatchProviders.Results.Keys)}");

            if (!tv.WatchProviders.Results.TryGetValue(region, out var wp))
            {
                Debug.WriteLine($"Movieverse: SKIP [{item.Id}] — region '{region}' not found");
                return;
            }

            providers = (wp.FlatRate ?? Enumerable.Empty<WatchProviderItem>())
                .Concat(wp.Free ?? Enumerable.Empty<WatchProviderItem>())
                .OrderBy(p => p.DisplayPriority ?? int.MaxValue)
                .ToList();
        }

        Debug.WriteLine($"Movieverse: [{item.Id}] providers count={providers?.Count ?? 0}");

        if (providers == null || !providers.Any())
        {
            Debug.WriteLine($"Movieverse: SKIP [{item.Id}] — no flat-rate/free providers in {region}");
            return;
        }

        var top = providers.First();

        // Stamp live object — UI updates immediately without page reload
        item.TopProviderId = top.ProviderId ?? 0;
        item.TopProviderName = top.ProviderName ?? "";
        item.TopProviderLogo = $"https://image.tmdb.org/t/p/w92{top.LogoPath}";

        Debug.WriteLine($"Movieverse: ENRICHED [{item.MediaType}:{item.Id}] → {item.TopProviderName}");

        // Persist minimal snapshot — only enrichment fields, not full media object
        var snapshot = SnapshotEnrichmentFields(item);
        await _cacheRepo.EnrichedMedia
            .SetAsync(EnrichmentKey(item.Id, item.MediaType), snapshot)
            .ConfigureAwait(false);

        Debug.WriteLine($"Movieverse: CACHED [{item.MediaType}:{item.Id}]");
    }

    private static string EnrichmentKey(int id, MediaType mediaType)
        => $"{id}_{mediaType}_enriched";
}

//public class EnrichmentService2
//{
//    private readonly TmdbService _tmdb;
//    private readonly OClient _omdb;
//    private readonly CacheRepo _cache;
//    private readonly StorageService _storageService;
//    private readonly Channel<WatchableVisualMedia> _queue = Channel.CreateUnbounded<WatchableVisualMedia>();

//    public event EventHandler<WatchableVisualMedia> OnMediaUpdated;

//    public EnrichmentService2(TmdbService tmdb, OClient omdb, CacheRepo cache, StorageService storageService)
//    {
//        _tmdb = tmdb;
//        _omdb = omdb;
//        _cache = cache;
//        _storageService = storageService;
//        _ = Task.Run(ProcessQueueAsync);
//    }

//    public void Enqueue(IEnumerable<WatchableVisualMedia> items)
//    {
//        foreach (var item in items) _queue.Writer.TryWrite(item);
//    }

//    public async Task<List<WatchableVisualMedia>> GetCachedWatchableItemsAsync()
//    {
//        try
//        {
//            // Access the dedicated EnrichedMedia cache from your Repo
//            var allEnriched = await _cache.EnrichedMedia.GetAllAsync();

//            // Return items that are marked as watchable, 
//            // sorted by the most recently enriched (freshness).
//            return allEnriched
//                .Where(x => x.IsWatchable)
//                .OrderByDescending(x => x.LastEnriched)
//                .Take(10) // Keep the row snappy
//                .ToList();
//        }
//        catch (Exception ex)
//        {
//            Debug.WriteLine($"Movieverse: Failed to get cached watchable items: {ex.Message}");
//            return new List<WatchableVisualMedia>();
//        }
//    }

//    public async Task StampFromCacheAsync(IEnumerable<WatchableVisualMedia> items)
//    {
//        foreach (var item in items)
//        {
//            // Accessing the generic Cache<T> via your EnrichedMedia lazy property in CacheRepo
//            // We use item.Id.ToString() as the key to match your Cache<T> logic
//            var cached = await _cache.EnrichedMedia.TryGetAsync(item.Id.ToString()).ConfigureAwait(false);

//            if (cached != null)
//            {
//                // Stamp the cached properties onto the current live object
//                item.TopProviderId = cached.TopProviderId;
//                item.TopProviderName = cached.TopProviderName;
//                item.TopProviderLogo = cached.TopProviderLogo;
//                item.ProviderDeepLink = cached.ProviderDeepLink;
//                item.IsWatchable = cached.IsWatchable;
//                item.ImdbRating = cached.ImdbRating;
//                item.LastEnriched = cached.LastEnriched;
//            }
//        }
//    }

//    public void StampWatchlistState(
//        IEnumerable<WatchableVisualMedia> items,
//        MediaType mediaType = MediaType.Movie)
//    {
//        if (items == null) return;

//        var watchlistIds = _storageService.GetWatchlistIds(mediaType);
//        var historyIds = _storageService.GetHistoryIds(mediaType);

//        foreach (var item in items)
//        {
//            item.IsOnWatchlist = watchlistIds.Contains(item.Id);
//            item.IsOnHistory = historyIds.Contains(item.Id);
//        }
//    }

//    /// <summary>
//    /// Updates IsOnWatchlist on a single item after a quick-action toggle.
//    /// Call immediately after AddToStorage / RemoveFromStorage so the UI
//    /// reflects the change without reloading the page.
//    /// </summary>
//    public void UpdateWatchlistState(WatchableVisualMedia item, bool isOnWatchlist)
//    {
//        if (item != null) item.IsOnWatchlist = isOnWatchlist;
//    }

//    /// <summary>
//    /// Updates IsOnHistory on a single item after a quick-action toggle.
//    /// </summary>
//    public void UpdateHistoryState(WatchableVisualMedia item, bool isOnHistory)
//    {
//        if (item != null) item.IsOnHistory = isOnHistory;
//    }

//    private async Task ProcessQueueAsync()
//    {
//        var region = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName;

//        await foreach (var item in _queue.Reader.ReadAllAsync())
//        {
//            try
//            {
//                List<WatchProviderItem> providers = null;
//                if (item.MediaType == MediaType.Movie)
//                {
//                    // GetMovieAsync is a cache hit if PrefetchAsync already ran — no network call.
//                    // If not prefetched, makes one API call — acceptable since this is background work.
//                    var movie = await _tmdb.GetMovieAsync(item.Id).ConfigureAwait(false);
//                    if (movie?.WatchProviders?.Results == null) return;
//                    if (!movie.WatchProviders.Results.TryGetValue(region, out var wp)) return;

//                    // Flat-rate (subscription) and free only — no rent/buy
//                    providers = (wp.FlatRate ?? Enumerable.Empty<WatchProviderItem>())
//                        .Concat(wp.Free ?? Enumerable.Empty<WatchProviderItem>())
//                        .OrderBy(p => p.DisplayPriority ?? int.MaxValue)
//                        .ToList();
//                }
//                else if (item.MediaType == MediaType.Tv)
//                {
//                    var tv = await _tmdb.GetTvShow(item.Id).ConfigureAwait(false);
//                    if (tv?.WatchProviders?.Results == null) return;
//                    if (!tv.WatchProviders.Results.TryGetValue(region, out var wp)) return;

//                    providers = (wp.FlatRate ?? Enumerable.Empty<WatchProviderItem>())
//                        .Concat(wp.Free ?? Enumerable.Empty<WatchProviderItem>())
//                        .OrderBy(p => p.DisplayPriority ?? int.MaxValue)
//                        .ToList();
//                }

//                if (providers == null || !providers.Any()) return;

//                var top = providers.First();

//                // Stamp the live object so the UI updates immediately (no page reload)
//                item.TopProviderId = top.ProviderId ?? 0;
//                item.TopProviderName = top.ProviderName ?? "";
//                item.TopProviderLogo = $"https://image.tmdb.org/t/p/w92{top.LogoPath}";

//                item.LastEnriched = DateTime.Now;

//                // 4. Update Cache and UI
//                await _cache.UpsertMediaAsync(item);
//                OnMediaUpdated?.Invoke(this, item);
//                await Task.Delay(200); // Respect API rate limits
//            }
//            catch (Exception ex) { Debug.WriteLine($"Enrichment Error: {ex.Message}"); }
//        }
//    }
//}