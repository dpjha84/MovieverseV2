using Movieverse.Caching;
using Movieverse.Models;
using OMDbApiNet.Model;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

#if ANDROID
using Android.Health.Connect.DataTypes;
#endif

//using Sentry;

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
    private readonly IGoogleAuthService _firebaseService;

    public const string WatchlistMovie = "watchlist-movie";
    public const string WatchlistSeries = "watchlist-series";
    public const string WatchlistEpisode = "watchlist-episode";

    public const string HistoryMovie = "history-movie";
    public const string HistorySeries = "history-series";
    public const string HistoryEpisode = "history-episode";

    public const string FavoritePeople = "favorite-people";

    public StorageService(IGoogleAuthService firebaseService)
    {
        //      _movieWatchList = Get<WatchableVisualMedia>(WatchlistMovie);
        //      _tvShowWatchList = Get<WatchableVisualMedia>(WatchlistSeries);
        //      //_seasonWatchList = Get<WatchableVisualMedia>("seasonWatchlist");
        //      _episodeWatchList = Get<WatchableVisualMedia>(WatchlistEpisode);

        //_movieHistory = Get<WatchableVisualMedia>(HistoryMovie);
        //      _tvShowHistory = Get<WatchableVisualMedia>(HistorySeries);
        //      //_seasonHistory = Get<WatchableVisualMedia>("seasonHistory");
        //      _episodeHistory = Get<WatchableVisualMedia>(HistoryEpisode);

        ////_historyList = Get<WatchableVisualMedia>(HistoryMovie);
        //_searchHistoryList = GetSearchHistoryInternal();
        //      _favPeople = Get<WatchableVisualMedia>(FavoritePeople);

        _firebaseService = firebaseService;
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

    public async Task Init()
    {
        await LoadFromStorage(WatchlistMovie, _movieWatchList);
        await LoadFromStorage(WatchlistSeries, _tvShowWatchList);
        await LoadFromStorage(WatchlistEpisode, _episodeWatchList);

        await LoadFromStorage(HistoryMovie, _movieHistory);
        await LoadFromStorage(HistorySeries, _tvShowHistory);
        await LoadFromStorage(HistoryEpisode, _episodeHistory);

        await LoadFromStorage(FavoritePeople, _favPeople);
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
        var list = new List<T>();
        var cacheInDisk = LocalCache.Instance.Get(key);
        if (!string.IsNullOrWhiteSpace(cacheInDisk))
            try
            {
                list = Deserialize<List<T>>(cacheInDisk);
            }
            catch (Exception)
            {
            }

        return list;
    }

    //public void SetLastAdShownTime()
    //{
    //	var currentTime = DateTime.Now;
    //	//ToastHelper.Show($"Setting last ad time: {currentTime}");
    //	LocalCache.Instance.Set("lastAdShownTime", currentTime.ToString(CultureInfo.InvariantCulture));
    //}
    //public bool ShouldShowAd()
    //{
    //	var lastAdShownTime = LocalCache.Instance.Get("lastAdShownTime");

    //	if (!DateTime.TryParse(lastAdShownTime, CultureInfo.InvariantCulture, out var time))
    //		return true;


    //	var currentTime = DateTime.Now;
    //	var diff = currentTime.Subtract(time);
    //	var shouldShow = diff > TimeSpan.FromHours(3);
    //	return shouldShow;
    //}

    //private Stack<WatchableVisualMedia> GetSearchHistoryInternal()
    //   {
    //       var list = new Stack<WatchableVisualMedia>();
    //       var cacheInDisk = LocalCache.Instance.Get("searchHistory");
    //       if (!string.IsNullOrWhiteSpace(cacheInDisk))
    //           try
    //           {
    //               list = Deserialize<Stack<WatchableVisualMedia>>(cacheInDisk);
    //           }
    //           catch (Exception)
    //           {
    //           }

    //       return list;
    //   }

    //public bool IsFavorite(int personId)
    //{
    //    return _favPeople.Any(x => x.Id == personId);
    //}

    public static bool SearchHistoryExists()
    {
        return _searchHistoryList.Any();
    }

    //   public bool IsWatchlist(int movieId, MediaType mediaType)
    //   {
    //    switch (mediaType)
    //    {
    //		case MediaType.Movie:
    //			return _movieWatchList.Any(x => x.Id == movieId);
    //		case MediaType.Tv:
    //			return _tvShowWatchList.Any(x => x.Id == movieId);
    //		case MediaType.Season:
    //			return _seasonWatchList.Any(x => x.Id == movieId);
    //		case MediaType.Episode:
    //			return _episodeWatchList.Any(x => x.Id == movieId);
    //		default:
    //			return false;
    //	}
    //}

    //public bool IsHistory(int movieId, MediaType mediaType)
    //{
    //	switch (mediaType)
    //	{
    //		case MediaType.Movie:
    //			return _movieHistory.Any(x => x.Id == movieId);
    //		case MediaType.Tv:
    //			return _tvShowHistory.Any(x => x.Id == movieId);
    //		case MediaType.Season:
    //			return _seasonHistory.Any(x => x.Id == movieId);
    //		case MediaType.Episode:
    //			return _episodeHistory.Any(x => x.Id == movieId);
    //		default:
    //			return false;
    //	}
    //}

    //public void AddToFavorites(WatchableVisualMedia person)
    //{
    //	if (IsFavorite(person.Id))
    //		return;

    //	_favPeople.Add(person);
    //	LocalCache.Instance.Set("favPersonList", Serialize(_favPeople));
    //}

    //public void RemoveFromFavorites(WatchableVisualMedia person)
    //{
    //	if (!IsFavorite(person.Id))
    //		return;

    //	_favPeople.RemoveAll(x => x.Id == person.Id);
    //	LocalCache.Instance.Set("favPersonList", Serialize(_favPeople));
    //	SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromFavorites: {person.Id} {person.Name}"));
    //}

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

    public async Task AddToStorage(string collection, WatchableVisualMedia media)
    {
        if (_firebaseService.UserLoggedIn)
        {
            await _firebaseService.AddToCollection(collection, media);
        }
        else
        {
            var data = Serialize(_movieWatchList);
            LocalCache.Instance.Set(collection, data);
        }
    }
    public async Task RemoveFromStorage(string collection, WatchableVisualMedia media)
    {
        if (_firebaseService.UserLoggedIn)
        {
            await _firebaseService.RemoveFromCollection(collection, media.Id);
        }
        else
        {
            var data = Serialize(_movieWatchList);
            LocalCache.Instance.Set(collection, data);
        }
    }

    //   public async Task AddToWatchListAsync(WatchableVisualMedia media)
    //{
    //	switch (media.MediaType)
    //	{
    //		case MediaType.Movie:
    //			if (_movieWatchList.Contains(media))
    //				return;
    //			_movieWatchList.Add(media);
    //			await AddToStorage("watchlist-movie", media);				
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Tv:
    //			if (_tvShowWatchList.Contains(media))
    //				return;
    //			_tvShowWatchList.Add(media);
    //               await AddToStorage("watchlist-series", media);
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
    //			break;
    //		//case MediaType.Season:
    //		//	if (_seasonWatchList.Contains(media))
    //		//		return;
    //		//	_seasonWatchList.Add(media);
    //  //             await AddToStorage("watchlist-season", media);
    //  //             SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
    //		//	break;
    //		case MediaType.Episode:
    //			if (_episodeWatchList.Contains(media))
    //				return;
    //			_episodeWatchList.Add(media);
    //               await AddToStorage("watchlist-episode", media);
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
    //			break;
    //	}
    //}
    //public async Task AddToHistory(WatchableVisualMedia media)
    //{
    //	switch (media.MediaType)
    //	{
    //		case MediaType.Movie:
    //			if (_movieHistory.Contains(media))
    //				return;
    //			_movieHistory.Add(media);
    //               await AddToStorage("history-movie", media);
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Tv:
    //			if (_tvShowWatchList.Contains(media))
    //				return;
    //			_tvShowHistory.Add(media);
    //               await AddToStorage(HistorySeries, media);
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
    //			break;
    //		//case MediaType.Season:
    //		//	if (_seasonHistory.Contains(media))
    //		//		return;
    //		//	_seasonHistory.Add(media);
    //  //             await AddToStorage("history-season", media);
    //  //             SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
    //		//	break;
    //		case MediaType.Episode:
    //			if (_episodeHistory.Contains(media))
    //				return;
    //			_episodeHistory.Add(media);
    //               await AddToStorage("history-episode", media);
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
    //			break;
    //	}
    //}

    //public async Task RemoveFromWatchList(WatchableVisualMedia media)
    //{
    //	switch (media.MediaType)
    //	{
    //		case MediaType.Movie:
    //			if (!IsWatchlist(media.Id, media.MediaType))
    //				return;

    //			_movieWatchList.RemoveAll(x => x.Id == media.Id);
    //			await RemoveFromStorage("watchlist-movie", media);
    //               SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Tv:
    //			if (!IsWatchlist(media.Id, media.MediaType))
    //				return;

    //			_tvShowWatchList.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set(WatchlistSeries, Serialize(_tvShowWatchList));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Season:
    //			if (!IsWatchlist(media.Id, media.MediaType))
    //				return;

    //			_seasonWatchList.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set("seasonWatchList", Serialize(_seasonWatchList));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Episode:
    //			if (!IsWatchlist(media.Id, media.MediaType))
    //				return;

    //			_episodeWatchList.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set(WatchlistEpisode, Serialize(_episodeWatchList));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
    //			break;
    //	}
    //   }
    //public void RemoveFromHistory(WatchableVisualMedia media)
    //{
    //	switch (media.MediaType)
    //	{
    //		case MediaType.Movie:
    //			if (!IsHistory(media.Id, media.MediaType))
    //				return;

    //			_movieHistory.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set(HistoryMovie, Serialize(_movieHistory));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Tv:
    //			if (!IsHistory(media.Id, media.MediaType))
    //				return;

    //			_tvShowHistory.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set("tvShowHistory", Serialize(_tvShowHistory));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Season:
    //			if (!IsHistory(media.Id, media.MediaType))
    //				return;

    //			_seasonHistory.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set("seasonHistory", Serialize(_seasonHistory));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
    //			break;
    //		case MediaType.Episode:
    //			if (!IsHistory(media.Id, media.MediaType))
    //				return;

    //			_episodeHistory.RemoveAll(x => x.Id == media.Id);
    //			LocalCache.Instance.Set("episodeHistory", Serialize(_episodeHistory));
    //			SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
    //			break;
    //	}
    //}

    //   public static void AddToSearchHistory(WatchableVisualMedia media)
    //   {
    //       if (_searchHistoryList.Contains(media))
    //           return;
    //       _searchHistoryList.Push(media);
    //       LocalCache.Instance.Set("searchHistory", Serialize(_searchHistoryList));
    //       SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToSearchHistory: {media.Id} {media.Name}"));
    //   }

    public static void ClearSearchHistory()
    {
        _searchHistoryList.Clear();
        LocalCache.Instance.Set("searchHistory", Serialize(_searchHistoryList));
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

    //public static string GetViewType()
    //{
    //    var typeInDisk = LocalCache.Instance.Get("viewType");
    //    if (string.IsNullOrWhiteSpace(typeInDisk))
    //    {
    //        LocalCache.Instance.Set("viewType", "grid");
    //        return "grid";
    //    }

    //    return typeInDisk;
    //}

    //public static void SetViewType(string view)
    //{
    //    LocalCache.Instance.Set("viewType", view);
    //}
}