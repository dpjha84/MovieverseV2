using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Movieverse.Caching;
using Movieverse.Models;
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

    public StorageService()
    {
        _movieWatchList = Get<WatchableVisualMedia>("movieWatchlist");
        _tvShowWatchList = Get<WatchableVisualMedia>("tvShowWatchList");
        _seasonWatchList = Get<WatchableVisualMedia>("seasonWatchlist");
        _episodeWatchList = Get<WatchableVisualMedia>("episodeWatchList");

		_movieHistory = Get<WatchableVisualMedia>("movieHistory");
        _tvShowHistory = Get<WatchableVisualMedia>("tvShowHistory");
        _seasonHistory = Get<WatchableVisualMedia>("seasonHistory");
        _episodeHistory = Get<WatchableVisualMedia>("episodeHistory");

		//_historyList = Get<WatchableVisualMedia>("movieHistory");
		_searchHistoryList = GetSearchHistoryInternal();
        _favPeople = Get<WatchableVisualMedia>("favPersonList");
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

	public void SetLastAdShownTime()
	{
		var currentTime = DateTime.Now;
		//ToastHelper.Show($"Setting last ad time: {currentTime}");
		LocalCache.Instance.Set("lastAdShownTime", currentTime.ToString(CultureInfo.InvariantCulture));
	}
	public bool ShouldShowAd()
	{
		var lastAdShownTime = LocalCache.Instance.Get("lastAdShownTime");

		if (!DateTime.TryParse(lastAdShownTime, CultureInfo.InvariantCulture, out var time))
			return true;
			

		var currentTime = DateTime.Now;
		var diff = currentTime.Subtract(time);
		var shouldShow = diff > TimeSpan.FromHours(3);
		return shouldShow;
	}

	private Stack<WatchableVisualMedia> GetSearchHistoryInternal()
    {
        var list = new Stack<WatchableVisualMedia>();
        var cacheInDisk = LocalCache.Instance.Get("searchHistory");
        if (!string.IsNullOrWhiteSpace(cacheInDisk))
            try
            {
                list = Deserialize<Stack<WatchableVisualMedia>>(cacheInDisk);
            }
            catch (Exception)
            {
            }

        return list;
    }

    public bool IsFavorite(int personId)
    {
        return _favPeople.Any(x => x.Id == personId);
    }

    public static bool SearchHistoryExists()
    {
        return _searchHistoryList.Any();
    }

    public bool IsWatchlist(int movieId, MediaType mediaType)
    {
	    switch (mediaType)
	    {
			case MediaType.Movie:
				return _movieWatchList.Any(x => x.Id == movieId);
			case MediaType.Tv:
				return _tvShowWatchList.Any(x => x.Id == movieId);
			case MediaType.Season:
				return _seasonWatchList.Any(x => x.Id == movieId);
			case MediaType.Episode:
				return _episodeWatchList.Any(x => x.Id == movieId);
			default:
				return false;
		}
	}

	public bool IsHistory(int movieId, MediaType mediaType)
	{
		switch (mediaType)
		{
			case MediaType.Movie:
				return _movieHistory.Any(x => x.Id == movieId);
			case MediaType.Tv:
				return _tvShowHistory.Any(x => x.Id == movieId);
			case MediaType.Season:
				return _seasonHistory.Any(x => x.Id == movieId);
			case MediaType.Episode:
				return _episodeHistory.Any(x => x.Id == movieId);
			default:
				return false;
		}
	}

	public void AddToFavorites(WatchableVisualMedia person)
	{
		if (IsFavorite(person.Id))
			return;

		_favPeople.Add(person);
		LocalCache.Instance.Set("favPersonList", Serialize(_favPeople));
	}

	public void RemoveFromFavorites(WatchableVisualMedia person)
	{
		if (!IsFavorite(person.Id))
			return;

		_favPeople.RemoveAll(x => x.Id == person.Id);
		LocalCache.Instance.Set("favPersonList", Serialize(_favPeople));
		SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromFavorites: {person.Id} {person.Name}"));
	}

	public void AddToWatchList(WatchableVisualMedia media)
	{
		switch (media.MediaType)
		{
			case MediaType.Movie:
				if (_movieWatchList.Contains(media))
					return;
				_movieWatchList.Add(media);
				var data = Serialize(_movieWatchList);
				LocalCache.Instance.Set("movieWatchlist", data);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
				break;
			case MediaType.Tv:
				if (_tvShowWatchList.Contains(media))
					return;
				_tvShowWatchList.Add(media);
				var data2 = Serialize(_tvShowWatchList);
				LocalCache.Instance.Set("tvShowWatchList", data2);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
				break;
			case MediaType.Season:
				if (_seasonWatchList.Contains(media))
					return;
				_seasonWatchList.Add(media);
				var data3 = Serialize(_seasonWatchList);
				LocalCache.Instance.Set("seasonWatchList", data3);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
				break;
			case MediaType.Episode:
				if (_episodeWatchList.Contains(media))
					return;
				_episodeWatchList.Add(media);
				var data4 = Serialize(_episodeWatchList);
				LocalCache.Instance.Set("episodeWatchList", data4);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToWatchList: {media.Id} {media.Name}"));
				break;
		}
	}
	public void AddToHistory(WatchableVisualMedia media)
	{
		switch (media.MediaType)
		{
			case MediaType.Movie:
				if (_movieHistory.Contains(media))
					return;
				_movieHistory.Add(media);
				var data = Serialize(_movieHistory);
				LocalCache.Instance.Set("movieHistory", data);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
				break;
			case MediaType.Tv:
				if (_tvShowWatchList.Contains(media))
					return;
				_tvShowHistory.Add(media);
				var data2 = Serialize(_tvShowHistory);
				LocalCache.Instance.Set("tvShowHistory", data2);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
				break;
			case MediaType.Season:
				if (_seasonHistory.Contains(media))
					return;
				_seasonHistory.Add(media);
				var data3 = Serialize(_seasonHistory);
				LocalCache.Instance.Set("seasonHistory", data3);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
				break;
			case MediaType.Episode:
				if (_episodeHistory.Contains(media))
					return;
				_episodeHistory.Add(media);
				var data4 = Serialize(_episodeHistory);
				LocalCache.Instance.Set("episodeHistory", data4);
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToHistory: {media.Id} {media.Name}"));
				break;
		}
	}

	public void RemoveFromWatchList(WatchableVisualMedia media)
	{
		switch (media.MediaType)
		{
			case MediaType.Movie:
				if (!IsWatchlist(media.Id, media.MediaType))
					return;

				_movieWatchList.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("movieWatchlist", Serialize(_movieWatchList));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
				break;
			case MediaType.Tv:
				if (!IsWatchlist(media.Id, media.MediaType))
					return;

				_tvShowWatchList.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("tvShowWatchList", Serialize(_tvShowWatchList));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
				break;
			case MediaType.Season:
				if (!IsWatchlist(media.Id, media.MediaType))
					return;

				_seasonWatchList.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("seasonWatchList", Serialize(_seasonWatchList));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
				break;
			case MediaType.Episode:
				if (!IsWatchlist(media.Id, media.MediaType))
					return;

				_episodeWatchList.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("episodeWatchList", Serialize(_episodeWatchList));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromWatchList: {media.Id} {media.Name}"));
				break;
		}
    }
	public void RemoveFromHistory(WatchableVisualMedia media)
	{
		switch (media.MediaType)
		{
			case MediaType.Movie:
				if (!IsHistory(media.Id, media.MediaType))
					return;

				_movieHistory.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("movieHistory", Serialize(_movieHistory));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
				break;
			case MediaType.Tv:
				if (!IsHistory(media.Id, media.MediaType))
					return;

				_tvShowHistory.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("tvShowHistory", Serialize(_tvShowHistory));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
				break;
			case MediaType.Season:
				if (!IsHistory(media.Id, media.MediaType))
					return;

				_seasonHistory.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("seasonHistory", Serialize(_seasonHistory));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
				break;
			case MediaType.Episode:
				if (!IsHistory(media.Id, media.MediaType))
					return;

				_episodeHistory.RemoveAll(x => x.Id == media.Id);
				LocalCache.Instance.Set("episodeHistory", Serialize(_episodeHistory));
				SentryHelper.Send(() => SentrySdk.CaptureMessage($"RemoveFromHistory: {media.Id} {media.Name}"));
				break;
		}
	}

    public static void AddToSearchHistory(WatchableVisualMedia media)
    {
        if (_searchHistoryList.Contains(media))
            return;
        _searchHistoryList.Push(media);
        LocalCache.Instance.Set("searchHistory", Serialize(_searchHistoryList));
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"AddToSearchHistory: {media.Id} {media.Name}"));
    }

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
			case MediaType.Season:
				return _seasonWatchList;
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
			    break;
		    case MediaType.Tv:
			    return _tvShowHistory;
			    break;
		    case MediaType.Season:
			    return _seasonHistory;
			    break;
		    case MediaType.Episode:
			    return _episodeHistory;
			    break;
			default:
			    return new List<WatchableVisualMedia>();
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