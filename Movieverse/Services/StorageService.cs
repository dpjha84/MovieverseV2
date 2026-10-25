using Movieverse.Caching;
using Movieverse.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Movieverse.Services;

public class StorageService
{
    private static readonly JsonSerializerOptions options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };

    private static List<WatchableVisualMedia> _movieWatchList = new();
    private static List<WatchableVisualMedia> _tvShowWatchList = new();
    private static List<WatchableVisualMedia> _seasonWatchList = new();
    private static List<WatchableVisualMedia> _episodeWatchList = new();

    private static List<WatchableVisualMedia> _movieHistory = new();
    private static List<WatchableVisualMedia> _tvShowHistory = new();
    private static List<WatchableVisualMedia> _seasonHistory = new();
    private static List<WatchableVisualMedia> _episodeHistory = new();

    private static Stack<WatchableVisualMedia> _searchHistoryList = new();
    private static List<WatchableVisualMedia> _favPeople = new();

    private readonly IAuthService _firebaseService;
    private readonly ILocalCache _localCache;
    private readonly IWeeklyRecapService _weeklyRecapService;
    private static bool _isInitialized;
    private static readonly SemaphoreSlim _initLock = new(1, 1);

    public const string WatchlistMovie = "watchlist-movie";
    public const string WatchlistSeries = "watchlist-series";
    public const string WatchlistSeason = "watchlist-season";
    public const string WatchlistEpisode = "watchlist-episode";

    public const string HistoryMovie = "history-movie";
    public const string HistorySeries = "history-series";
    public const string HistorySeason = "history-season";
    public const string HistoryEpisode = "history-episode";

    public const string FavoritePeople = "favorite-people";

    public StorageService(
        IAuthService firebaseService,
        ILocalCache localCache,
        IWeeklyRecapService weeklyRecapService = null)
    {
        _firebaseService = firebaseService;
        _localCache = localCache;
        _weeklyRecapService = weeklyRecapService;
    }

    public bool CanWrite => _firebaseService.CanWrite;

    public void ResetInitialization() => _isInitialized = false;

    private async Task LoadFromStorage(string collection, List<WatchableVisualMedia> list)
    {
        var items = _firebaseService.CanWrite
            ? await _firebaseService.GetDocuments(collection)
            : await Get<WatchableVisualMedia>(collection);

        list.Clear();
        foreach (var item in items)
        {
            if (collection.StartsWith("watchlist"))
                item.IsOnWatchlist = true;
            else if (collection.StartsWith("history"))
                item.IsOnHistory = true;
            list.Add(item);
        }
    }

    public async Task Init(bool forceRefresh = false)
    {
        await _initLock.WaitAsync();
        try
        {
            if (_isInitialized && !forceRefresh)
                return;

            await Task.WhenAll(
                LoadFromStorage(WatchlistMovie, _movieWatchList),
                LoadFromStorage(WatchlistSeries, _tvShowWatchList),
                LoadFromStorage(WatchlistSeason, _seasonWatchList),
                LoadFromStorage(WatchlistEpisode, _episodeWatchList),
                LoadFromStorage(HistoryMovie, _movieHistory),
                LoadFromStorage(HistorySeries, _tvShowHistory),
                LoadFromStorage(HistorySeason, _seasonHistory),
                LoadFromStorage(HistoryEpisode, _episodeHistory),
                LoadFromStorage(FavoritePeople, _favPeople)
            );

            _isInitialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    // ── Fast HashSet lookups — O(1) per item ─────────────────────────────────
    // Call these after Init() to stamp IsOnWatchlist / IsOnHistory on list items
    // without making a Firestore/disk read per item.

    /// <summary>
    /// Returns a HashSet of all watchlisted movie IDs for instant O(1) lookup.
    /// Call after Init() — reads from in-memory list, no I/O.
    /// </summary>
    public HashSet<int> GetWatchlistIds(MediaType mediaType = MediaType.Movie)
    {
        var list = mediaType switch
        {
            MediaType.Movie => _movieWatchList,
            MediaType.Tv => _tvShowWatchList,
            _ => new List<WatchableVisualMedia>()
        };
        return list.Select(x => x.Id).ToHashSet();
    }

    /// <summary>
    /// Returns a HashSet of all history movie IDs for instant O(1) lookup.
    /// Call after Init() — reads from in-memory list, no I/O.
    /// </summary>
    public HashSet<int> GetHistoryIds(MediaType mediaType = MediaType.Movie)
    {
        var list = mediaType switch
        {
            MediaType.Movie => _movieHistory,
            MediaType.Tv => _tvShowHistory,
            _ => new List<WatchableVisualMedia>()
        };
        return list.Select(x => x.Id).ToHashSet();
    }

    // ── Per-item check (used on detail pages) ────────────────────────────────
    public async Task<bool> InCollection(string collection, int mediaId)
    {
        if (_isInitialized && GetCachedCollection(collection) is { } cachedItems)
            return cachedItems.Any(item => item.Id == mediaId);

        var docs = _firebaseService.CanWrite
            ? await _firebaseService.GetDocuments(collection)
            : await Get<WatchableVisualMedia>(collection);

        return docs.Any(x => x.Id == mediaId);
    }

    private static IEnumerable<WatchableVisualMedia>? GetCachedCollection(string collection)
    {
        return collection switch
        {
            WatchlistMovie => _movieWatchList,
            WatchlistSeries => _tvShowWatchList,
            WatchlistSeason => _seasonWatchList,
            WatchlistEpisode => _episodeWatchList,
            HistoryMovie => _movieHistory,
            HistorySeries => _tvShowHistory,
            HistorySeason => _seasonHistory,
            HistoryEpisode => _episodeHistory,
            FavoritePeople => _favPeople,
            _ => null
        };
    }

    // ── Mutation ──────────────────────────────────────────────────────────────
    public async Task AddToStorage(string collection, WatchableVisualMedia media)
    {
        EnsureWriteAccess();
        await _firebaseService.AddToCollection(collection, media);
        _isInitialized = false;
        _weeklyRecapService?.RecordListUpdate("Added", media, GetCollectionLabel(collection));
    }

    public async Task RemoveFromStorage(string collection, WatchableVisualMedia media)
    {
        EnsureWriteAccess();
        await _firebaseService.RemoveFromCollection(collection, media.Id);
        _isInitialized = false;
        _weeklyRecapService?.RecordListUpdate("Removed", media, GetCollectionLabel(collection));
    }

    public Task<List<CustomMediaList>> GetCustomMediaLists()
    {
        EnsureWriteAccess();
        return _firebaseService.GetCustomMediaLists();
    }

    public Task<List<WatchableVisualMedia>> GetCustomMediaListItems(string listId)
    {
        EnsureWriteAccess();
        return _firebaseService.GetDocuments($"custom-list-{listId}");
    }

    public async Task<CustomMediaList> CreateCustomMediaList(string name, string description = null)
    {
        EnsureWriteAccess();
        var normalizedName = name.Trim();
        var lists = await _firebaseService.GetCustomMediaLists();
        if (lists.Any(list => string.Equals(list.Name, normalizedName, StringComparison.CurrentCultureIgnoreCase)))
            throw new InvalidOperationException("A list with that name already exists.");

        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        return await _firebaseService.CreateCustomMediaList(normalizedName, normalizedDescription);
    }

    public async Task<bool> IsInCustomMediaList(string listId, int mediaId)
    {
        EnsureWriteAccess();
        var items = await _firebaseService.GetDocuments($"custom-list-{listId}");
        return items.Any(item => item.Id == mediaId);
    }

    public Task AddToCustomMediaList(string listId, WatchableVisualMedia media)
    {
        EnsureWriteAccess();
        return AddToCustomMediaListAsync(listId, media);
    }

    private async Task AddToCustomMediaListAsync(string listId, WatchableVisualMedia media)
    {
        await _firebaseService.AddToCustomMediaList(listId, media);
        _weeklyRecapService?.RecordListUpdate("Added", media, "Custom list");
    }

    public async Task RemoveFromCustomMediaList(string listId, int mediaId)
    {
        EnsureWriteAccess();
        var media = (await GetCustomMediaListItems(listId)).FirstOrDefault(item => item.Id == mediaId);
        await _firebaseService.RemoveFromCustomMediaList(listId, mediaId);
        if (media != null)
            _weeklyRecapService?.RecordListUpdate("Removed", media, "Custom list");
    }

    private static string GetCollectionLabel(string collection) => collection switch
    {
        WatchlistMovie or WatchlistSeries or WatchlistSeason or WatchlistEpisode => "Watchlist",
        HistoryMovie or HistorySeries or HistorySeason or HistoryEpisode => "History",
        FavoritePeople => "Favorites",
        _ => "Your lists"
    };

    private void EnsureWriteAccess()
    {
        if (!CanWrite)
            throw new UnauthorizedAccessException("Log in to manage your watchlist, history, favorites, and custom lists.");
    }

    // ── Read-only accessors ───────────────────────────────────────────────────
    public IEnumerable<WatchableVisualMedia> GetWatchlist(MediaType mediaType = MediaType.Movie)
    {
        return mediaType switch
        {
            MediaType.Movie => _movieWatchList,
            MediaType.Tv => _tvShowWatchList,
            MediaType.Season => _seasonWatchList,
            MediaType.Episode => _episodeWatchList,
            _ => new List<WatchableVisualMedia>()
        };
    }

    public IEnumerable<WatchableVisualMedia> GetHistorylist(MediaType mediaType = MediaType.Movie)
    {
        return mediaType switch
        {
            MediaType.Movie => _movieHistory,
            MediaType.Tv => _tvShowHistory,
            MediaType.Season => _seasonHistory,
            MediaType.Episode => _episodeHistory,
            _ => Array.Empty<WatchableVisualMedia>()
        };
    }

    public IEnumerable<WatchableVisualMedia> GetSearchHistory() => _searchHistoryList;
    public IEnumerable<WatchableVisualMedia> GetFavoritePersonList() => _favPeople;
    public static bool SearchHistoryExists() => _searchHistoryList.Any();

    public void ClearSearchHistory() { }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static T Deserialize<T>(string value) => JsonSerializer.Deserialize<T>(value, options);

    private async Task<List<T>> Get<T>(string key)
    {
        var cacheInDisk = await _localCache.GetAsync(key);
        if (string.IsNullOrWhiteSpace(cacheInDisk)) return new List<T>();
        try { return JsonSerializer.Deserialize<List<T>>(cacheInDisk, options) ?? new(); }
        catch { return new List<T>(); }
    }
}