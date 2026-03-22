using Movieverse.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

#if ANDROID
using Android.Health.Connect.DataTypes;
#endif

//using Sentry;

namespace Movieverse.Services;

public interface ILocalCache
{
    string Get(string key);
    void Set(string key, string value);
}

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
    private readonly ILocalCache _localCache; // Injected
    private bool _isInitialized;

    public const string WatchlistMovie = "watchlist-movie";
    public const string WatchlistSeries = "watchlist-series";
    public const string WatchlistEpisode = "watchlist-episode";

    public const string HistoryMovie = "history-movie";
    public const string HistorySeries = "history-series";
    public const string HistoryEpisode = "history-episode";

    public const string FavoritePeople = "favorite-people";

    public StorageService(IAuthService firebaseService, ILocalCache localCache)
    {
        _firebaseService = firebaseService;
        _localCache = localCache;
    }

    public void ResetInitialization()
    {
        _isInitialized = false;
    }

    private async Task LoadFromStorage(string collection, List<WatchableVisualMedia> list)
    {
        var items = new List<WatchableVisualMedia>();
        if (_firebaseService.UserLoggedIn)
        {
            items = await _firebaseService.GetDocuments(collection);

        }
        else
        {
            items = Get<WatchableVisualMedia>(collection);
        }
        list.Clear();
        foreach (var item in items) list.Add(item);
    }

    
    public async Task Init(bool forceRefresh = false)
    {
        if (_isInitialized && !forceRefresh)
            return;
        
        await Task.WhenAll(
             LoadFromStorage(WatchlistMovie, _movieWatchList),
             LoadFromStorage(WatchlistSeries, _tvShowWatchList),
             LoadFromStorage(WatchlistEpisode, _episodeWatchList),
             LoadFromStorage(HistoryMovie, _movieHistory),
             LoadFromStorage(HistorySeries, _tvShowHistory),
             LoadFromStorage(HistoryEpisode, _episodeHistory),
             LoadFromStorage(FavoritePeople, _favPeople)
        );

        _isInitialized = true;
    }

    private static string Serialize<T>(T obj)
    {
        return JsonSerializer.Serialize(obj, options);
    }

    private static T Deserialize<T>(string value)
    {
        return JsonSerializer.Deserialize<T>(value, options);
    }

    private List<T> Get<T>(string key)
    {
        var cacheInDisk = _localCache.Get(key); // Use injected cache
        if (string.IsNullOrWhiteSpace(cacheInDisk)) return new List<T>();
        try
        {
            return JsonSerializer.Deserialize<List<T>>(cacheInDisk, options) ?? new();
        }
        catch
        {
            return new List<T>();
        }
    }

    public static bool SearchHistoryExists()
    {
        return _searchHistoryList.Any();
    }

    public async Task<bool> InCollection(string collection, int mediaId)
    {
        var docs = new List<WatchableVisualMedia>();
        if (_firebaseService.UserLoggedIn)
        {
            docs = await _firebaseService.GetDocuments(collection);
        }
        else
        {
            docs = Get<WatchableVisualMedia>(collection);
        }
        return docs.Any(x => x.Id == mediaId);
    }

    private List<WatchableVisualMedia> GetListByCollection(string collection)
    {
        return collection switch
        {
            WatchlistMovie => _movieWatchList,
            WatchlistSeries => _tvShowWatchList,
            WatchlistEpisode => _episodeWatchList,
            HistoryMovie => _movieHistory,
            HistorySeries => _tvShowHistory,
            HistoryEpisode => _episodeHistory,
            FavoritePeople => _favPeople,
            _ => throw new ArgumentOutOfRangeException(nameof(collection), $"Unsupported collection: {collection}")
        };
    }

    public async Task AddToStorage(string collection, WatchableVisualMedia media)
    {
        if (_firebaseService.UserLoggedIn)
        {
            await _firebaseService.AddToCollection(collection, media);
        }
        else
        {
            var list = GetListByCollection(collection);
            if(!list.Any(x => x.Id == media.Id))
            {
                list.Add(media);
                _localCache.Set(collection, Serialize(list));
            }
        }
        _isInitialized = false; // Force reload from storage on next access
    }
    public async Task RemoveFromStorage(string collection, WatchableVisualMedia media)
    {
        if (_firebaseService.UserLoggedIn)
        {
            await _firebaseService.RemoveFromCollection(collection, media.Id);
        }
        else
        {
            var list = GetListByCollection(collection);
            var itemToRemove = list.FirstOrDefault(x => x.Id == media.Id);
            if (itemToRemove != null && list.Remove(itemToRemove))
            {
                _localCache.Set(collection, Serialize(list));
            }
        }
        _isInitialized = false; // Force reload from storage on next access
    }

    public void ClearSearchHistory()
    {
        _searchHistoryList.Clear();
        _localCache.Set("searchHistory", Serialize(_searchHistoryList));
        SentryHelper.Send(() => SentrySdk.CaptureMessage("ClearSearchHistory"));
    }

    public IEnumerable<WatchableVisualMedia> GetWatchlist(MediaType mediaType = MediaType.Movie)
    {
        switch (mediaType)
        {
            case MediaType.Movie:
                return _movieWatchList;
                break;
            case MediaType.Tv:
                return _tvShowWatchList;
                break;
                //case MediaType.Season:
                //	return _seasonWatchList;
                break;
            case MediaType.Episode:
                return _episodeWatchList;
                break;
            default:
                return new List<WatchableVisualMedia>();
        }
    }

    public IEnumerable<WatchableVisualMedia> GetHistorylist(MediaType mediaType = MediaType.Movie)
    {
        switch (mediaType)
        {
            case MediaType.Movie:
                return _movieHistory;
            case MediaType.Tv:
                return _tvShowHistory;
            //case MediaType.Season:
            // return _seasonHistory;
            case MediaType.Episode:
                return _episodeHistory;
            default:
                return [];
        }
    }

    public IEnumerable<WatchableVisualMedia> GetSearchHistory()
    {
        return _searchHistoryList;
    }

    public IEnumerable<WatchableVisualMedia> GetFavoritePersonList()
    {
        return _favPeople;
    }
}