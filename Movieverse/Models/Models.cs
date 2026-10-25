using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging.Messages;
using Plugin.Firebase.Firestore;

namespace Movieverse.Models;

public interface IMedia
{
}

public class MovieList
{
    public bool SyncFetch { get; set; }
    public string Title { get; set; }
    public string Page { get; set; }
    public int PageNumber { get; set; }
    public Lazy<Task<IEnumerable<WatchableVisualMedia>>> Items { get; set; }
    public IEnumerable<IMedia> SyncItems { get; set; }
}

public class MovieList1
{
    public string Title { get; set; }
    public int Position { get; set; }
    public string Page { get; set; }
    public int PageNumber { get; set; } = 1;
    public IEnumerable<IMedia> Items { get; set; }
    public ObservableRangeCollection<IMedia> Container { get; set; }

    public void Add(MovieList1 list)
    {
        Container.AddRange(list.Items);
    }
}

public static class TmdbUrls
{
    public const string Trending = "3/trending/movie/week?language=en-US";
    public const string NetflixOriginals = "3/discover/tv?language=en-US&with_networks=213";
    public const string TopRated = "3/movie/top_rated?language=en-US";

    public const string Popular = "3/movie/popular?language=en-US";
    public const string PopularPeople = "3/person/popular?language=en-US";
    public const string Action = "3/discover/movie?language=en-US&with_genres=28";

    public static string Trailers(int movieId)
    {
        return $"3/movie/{movieId}/videos?language=en-US";
    }

    public static string SeriesTrailers(int movieId)
    {
        return $"3/tv/{movieId}/videos?language=en-US";
    }

    public static string GetMovieDetails(int movieId, string type = "movie")
    {
        return $"3/{type ?? "movie"}/{movieId}?language=en-US";
    }

    public static string GetSimilarMovies(int movieId, int page)
    {
        return $"3/movie/{movieId}/similar?page={page}&language=en-US";
    }

    public static string GetSimilarSeries(int movieId, int page)
    {
        return $"3/tv/{movieId}/similar?page={page}&language=en-US";
    }

    public static string GetPerson(int personId)
    {
        return $"3/person/{personId}?language=en-US";
    }

    public static string MovieDetail(int movieId)
    {
        return $"3/movie/{movieId}?language=en-US";
    }

    public static string SeriesDetail(int movieId)
    {
        return $"3/tv/{movieId}?language=en-US";
    }

    public static string MovieCasts(int movieId)
    {
        return $"3/movie/{movieId}/credits?language=en-US";
    }

    public static string SeriesCasts(int movieId)
    {
        return $"3/tv/{movieId}/credits?language=en-US";
    }

    public static string MovieReviews(int movieId, int page)
    {
        return $"3/movie/{movieId}/reviews?page={page}&language=en-US";
    }

    public static string CastMovies(int personId)
    {
        return $"3/person/{personId}/credits?language=en-US";
    }

    public static string CastImages(int personId)
    {
        return $"3/person/{personId}/images?language=en-US";
    }

    public static string SearchMovies(string query, int page)
    {
        return $"3/search/movie?query={query}&page={page}&language=en-US";
    }

    public static string SearchPersons(string query, int page)
    {
        return $"3/search/person?query={query}&page={page}&language=en-US";
    }

    public static string NowPlaying(string lang, string region)
    {
        var langParam = lang != null ? $"&with_original_language={lang}" : "";
        var url = $"3/movie/now_playing?language=en-US{langParam}&region={region}";
        return url;
    }

    public static string Upcoming(string lang, string region)
    {
        var langParam = lang != null ? $"&with_original_language={lang}" : "";
        var url = $"3/movie/upcoming?language=en-US{langParam}&region={region}";
        return url;
    }
}

public enum MediaType
{
    Movie,
    People,
    Tv,
    Video,
    Season,
    Episode,
    Genre
}
public enum MediaListType { Default, Video, Episode, Review, Discover, FullScreen, People, TopRated, Trending, Recommendations,
    WatchNow
}

public partial class MediaList : ObservableObject
{
    public int MediaId { get; set; }
    public string Title { get; set; }
    public string ListId { get; set; }
    [ObservableProperty] private string _extraInfo1;
    public string ExtraInfo2 { get; set; }
    public string Tag { get; set; }
    public string Page { get; set; }
    public int PageNumber { get; set; } = 1;
    public ObservableRangeCollection<WatchableVisualMedia> Container { get; set; }
    [ObservableProperty] private List<WatchableVisualMedia> _items = new();
    public bool IsEmpty => Items == null || Items.Count == 0;
    public bool HasItems => !IsEmpty;
    public bool IsPeopleList => ListType == MediaListType.People;
    public bool IsMediaList => !IsPeopleList;
    public int ContentHeight => IsEmpty ? 52 : IsPeopleList ? 200 : 250;
    public Func<Task<List<WatchableVisualMedia>>> Action { get; set; }
    public Func<Task<List<WatchableVisualMedia>>> Acion2 { get; set; }

    partial void OnItemsChanged(List<WatchableVisualMedia> value)
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(ContentHeight));
    }

    public MediaListType ListType => DetermineListType();

    private MediaListType DetermineListType()
    {
        if (string.IsNullOrEmpty(Title)) return MediaListType.Default;

        var titleLower = Title.ToLowerInvariant();

        if (titleLower.Contains("video") || titleLower.Contains("trailer")) return MediaListType.Video;
        if (titleLower.Contains("episode")) return MediaListType.Episode;
        if (titleLower.Contains("review")) return MediaListType.Review;
        if (titleLower.Contains("discover") || titleLower.Contains("genre")) return MediaListType.Discover;
        if (titleLower.Contains("full screen")) return MediaListType.FullScreen;
        if (titleLower.Contains("people") || titleLower.Contains("cast") || Tag == "People" ||
            titleLower.Contains("stars") || titleLower.Contains("crew")) return MediaListType.People;
        //if (titleLower.Contains("watch")) return MediaListType.WatchNow;
        if (titleLower.Contains("trending")) return MediaListType.Trending;
        if (titleLower.Contains("new from your tv watchlist")) return MediaListType.TopRated;
        if (titleLower.Contains("top rated")) return MediaListType.TopRated;
        if (titleLower.Contains("what should i watch")) return MediaListType.Recommendations;

        return MediaListType.Default;
    }
}

public class Language
{
    public string Name { get; set; }
    public bool Selected { get; set; }
}

public class ImageQuality
{
    public string Name { get; set; }
    public bool Selected { get; set; }
}

public class Country
{
    public string Name { get; set; }
    public bool Selected { get; set; }
}



//public class WatchableVisualMedia
//{
//    [FirestoreProperty("id")]
//    public int Id { get; set; }

//    [FirestoreDocumentId]
//    public string FirestoreId { get; set; }

//    [FirestoreProperty("name")]
//    public string Name { get; set; }

//    public MediaType MediaType { get; set; }

//    [FirestoreProperty("mediaType")]
//    public long MediaTypeInternal
//    {
//        get => (long)MediaType;
//        set => MediaType = (MediaType)value;
//    }

//    [FirestoreProperty("extraInfo")]
//    public string ExtraInfo { get; set; }

//    [FirestoreProperty("image")]
//    public string Image { get; set; }

//    [FirestoreProperty("backdrop")]
//    public string Backdrop { get; set; }

//    [FirestoreProperty("tmdbRating")]
//    public string TmdbRating { get; set; }

//    public int SeasonNumber { get; set; }
//    public int EpisodeNumber { get; set; }
//    public int SeriesId { get; set; }
//    public string SeriesName { get; set; }

//    // ── Enrichment fields — not persisted to Firestore, populated by EnrichmentService ──

//    /// <summary>
//    /// Top flat-rate/subscription provider name for the user's region.
//    /// e.g. "Netflix", "Prime Video". Null if not available on any platform.
//    /// </summary>
//    public string TopProviderName { get; set; }

//    /// <summary>
//    /// Full URL to the top provider's logo image (w92 size).
//    /// e.g. "https://image.tmdb.org/t/p/w92/abc123.jpg"
//    /// </summary>
//    public string TopProviderLogo { get; set; }

//    /// <summary>
//    /// TMDB provider ID of the top provider. Used by WatchProviderLauncher.
//    /// </summary>
//    public int TopProviderId { get; set; }

//    /// <summary>
//    /// True when TopProviderName is set — used for XAML IsVisible binding
//    /// without a converter.
//    /// </summary>
//    public bool IsWatchable => !string.IsNullOrEmpty(TopProviderName);

//    /// <summary>
//    /// Whether this item is in the user's watchlist.
//    /// Populated from StorageService.GetWatchlistIds() on home page load.
//    /// </summary>
//    public bool IsOnWatchlist { get; set; }

//    /// <summary>
//    /// Whether this item is in the user's watch history.
//    /// Populated from StorageService.GetHistoryIds() on home page load.
//    /// </summary>
//    public bool IsOnHistory { get; set; }
//}
public class EnrichedMediaData
{
    // ── Watch provider fields ─────────────────────────────────────────────────
    public int TopProviderId { get; set; }
    public string TopProviderName { get; set; }
    public string TopProviderLogo { get; set; }

    // ── Add future fields here, e.g: ─────────────────────────────────────────
    // public string ImdbRating    { get; set; }
    // public string ImdbId        { get; set; }
    // public string Certification { get; set; }  // e.g. "U/A", "18+"
    // public int    Runtime       { get; set; }

    /// <summary>
    /// Applies all enrichment fields to a WatchableVisualMedia item.
    ///
    /// This is the single method to update when adding new fields.
    /// Both StampFromCacheAsync (disk → live object on startup) and
    /// EnrichItemAsync (API → live object after background enrichment)
    /// call this — neither method needs to change when you add a field.
    /// </summary>
    public void ApplyTo(WatchableVisualMedia item)
    {
        if (item == null) return;

        item.TopProviderId = TopProviderId;
        item.TopProviderName = TopProviderName;
        item.TopProviderLogo = TopProviderLogo;

        // Add new fields here when you extend EnrichedMediaData:
        // item.ImdbRating    = ImdbRating;
        // item.Certification = Certification;
    }

    /// <summary>
    /// Creates an EnrichedMediaData from a WatchableVisualMedia item.
    /// Used in EnrichItemAsync to snapshot the enriched state for persistence.
    /// Update this when you add new fields to keep it in sync with ApplyTo.
    /// </summary>
    //public static EnrichedMediaData FromItem(WatchableVisualMedia item)
    //{
    //    return new EnrichedMediaData
    //    {
    //        TopProviderId = item.TopProviderId,
    //        TopProviderName = item.TopProviderName,
    //        TopProviderLogo = item.TopProviderLogo,

    //        // Add new fields here when you extend EnrichedMediaData:
    //        // ImdbRating    = item.ImdbRating,
    //        // Certification = item.Certification,
    //    };
    //}
    public static WatchableVisualMedia FromItem(WatchableVisualMedia item)
    {
        item.TopProviderId = item.TopProviderId;
        item.TopProviderName = item.TopProviderName;
        item.TopProviderLogo = item.TopProviderLogo;
        return item;
    }
}

public class CustomMediaList
{
    [FirestoreDocumentId]
    public string Id { get; set; }

    [FirestoreProperty("name")]
    public string Name { get; set; }

    [FirestoreProperty("description")]
    public string Description { get; set; }
}

public class FavoritePreference
{
    public int Id { get; set; }
    public MediaType MediaType { get; set; }
    public string Name { get; set; }
    public string Image { get; set; }
    public List<int> GenreIds { get; set; } = new();
}

public partial class WatchableVisualMedia : ObservableObject
{
    [FirestoreProperty("id")]
    public int Id { get; set; }

    [FirestoreDocumentId]
    public string FirestoreId { get; set; }

    [FirestoreProperty("name")]
    public string Name { get; set; }

    public MediaType MediaType { get; set; }

    [FirestoreProperty("mediaType")]
    public long MediaTypeInternal
    {
        get => (long)MediaType;
        set => MediaType = (MediaType)value;
    }

    public string ExtraInfo { get; set; }

    [FirestoreProperty("image")]
    public string Image { get; set; }

    [FirestoreProperty("genreIds")]
    public List<int> GenreIds { get; set; } = new();

    [FirestoreProperty("backdrop")]
    public string Backdrop { get; set; }

    [ObservableProperty]
    private string _imdbRating;

    [ObservableProperty]
    private bool _isWatchable;

    [ObservableProperty]
    private int _topProviderId;

    [ObservableProperty]
    private string _topProviderLogo;

    [ObservableProperty]
    private string _topProviderName;

    [ObservableProperty]
    private string _providerDeepLink;

    [ObservableProperty]
    private DateTime _lastEnriched;

    [ObservableProperty]
    private bool _isOnWatchlist;

    [ObservableProperty]
    private bool _isOnHistory;

    [ObservableProperty]
    private string _recommendationReason;

    public bool IsExpired => DateTime.Now - LastEnriched > TimeSpan.FromHours(48);
    public string WatchlistActionText => IsOnWatchlist ? "Remove from Watchlist" : "Add to Watchlist";

    public int SeasonNumber { get; set; }
    public int EpisodeNumber { get; set; }
    public int SeriesId { get; set; }
    public string SeriesName { get; set; }

    [FirestoreProperty("tmdbRating")]
    public string TmdbRating { get; set; }

    internal void ApplyTo(WatchableVisualMedia item)
    {
    }
}

public class SeriesDetailPageMedia : WatchableVisualMedia
{
    public bool Adult { get; set; }
    public List<CreatedBy> CreatedBy { get; set; }
    public List<int> EpisodeRunTime { get; set; }
    public string FirstAirDate { get; set; }
    public List<Genre> Genres { get; set; }
    public string Homepage { get; set; }
    public bool InProduction { get; set; }
    public List<string> Languages { get; set; }
    public string LastAirDate { get; set; }
    public LastEpisodeToAir LastEpisodeToAir { get; set; }
    public object NextEpisodeToAir { get; set; }
    public List<Network> Networks { get; set; }
    public int NumberOfEpisodes { get; set; }
    public int NumberOfSeasons { get; set; }
    public List<string> OriginCountry { get; set; }
    public string OriginalLanguage { get; set; }
    public string OriginalName { get; set; }
    public string Overview { get; set; }
    public double Popularity { get; set; }
    public string PosterPath { get; set; }
    public List<ProductionCompany> ProductionCompanies { get; set; }
    public List<ProductionCountry> ProductionCountries { get; set; }
    public List<Season> Seasons { get; set; }
    public List<SpokenLanguage> SpokenLanguages { get; set; }
    public string Status { get; set; }
    public string Tagline { get; set; }
    public string Type { get; set; }
    public double VoteAverage { get; set; }
    public int VoteCount { get; set; }
    public IEnumerable<WatchableVisualMedia> Cast { get; set; }
    public IEnumerable<WatchableVisualMedia> Similar { get; set; }
    public IEnumerable<WatchableVisualMedia> Trailers { get; set; }
}

public class MovieDetailPageMedia : WatchableVisualMedia
{
    public string OriginalLanguage { get; set; }
    public string ReleaseYear { get; set; }
    public List<Genre> Genres { get; set; }
    public string Tagline { get; set; }
    public string Budget { get; set; }
    public string Runtime { get; set; }
    public string Revenue { get; set; }
    public string ImdbId { get; set; }
    public string ImdbRating { get; set; }
    public string Overview { get; set; }

    public string ReleaseDate { get; set; }

    //public string TmdbRating { get; set; }
    public string GenreText { get; set; }
    public IEnumerable<WatchableVisualMedia> Cast { get; set; }
    public IEnumerable<WatchableVisualMedia> Similar { get; set; }
    public IEnumerable<WatchableVisualMedia> Trailers { get; set; }
    //public IEnumerable<ReviewResult> Reviews { get; set; }
}

public class PersonDetailPageMedia : WatchableVisualMedia
{
    public string BirthDay { get; set; }
    public string PlaceOfBirth { get; set; }
    public string Bio { get; set; }
    public IEnumerable<WatchableVisualMedia> Images { get; set; }
    public IEnumerable<WatchableVisualMedia> Movies { get; set; }
    public IEnumerable<WatchableVisualMedia> TvShows { get; set; }
}

public class WatchProvider1
{
    public int ProviderId { get; set; }
    public string ProviderName { get; set; }
    public string LogoPath { get; set; }
    public string LogoUrl { get; set; }
}