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
public enum MediaListType { Default, Video, Episode, Review, Discover, FullScreen, People, TopRated, Trending }

public class MediaList
{
    public int MediaId { get; set; }
    public string Title { get; set; }
    public string ExtraInfo1 { get; set; }
    public string ExtraInfo2 { get; set; }
    public string Tag { get; set; }
    public string Page { get; set; }
    public int PageNumber { get; set; } = 1;
    public ObservableRangeCollection<WatchableVisualMedia> Container { get; set; }
    public List<WatchableVisualMedia> Items { get; set; } = new();
    public Func<Task<List<WatchableVisualMedia>>> Action { get; set; }
    public Func<Task<List<WatchableVisualMedia>>> Acion2 { get; set; }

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
        if (titleLower.Contains("trending")) return MediaListType.Trending;
        if (titleLower.Contains("top rated")) return MediaListType.TopRated;

        return MediaListType.Default;
    }
}

//public class IdentifiableMedia
//{
//    public string IdString;

//    public IdentifiableMedia()
//    {
//        IdString = Id.ToString();
//    }

//    [FirestoreProperty("id")]
//    public virtual int Id { get; set; }

//    [FirestoreDocumentId]
//    public string FirestoreId { get; set; }

//    public MediaType MediaType { get; set; }
//}

//public class VisualMedia : IdentifiableMedia
//{

//    [FirestoreProperty("name")]
//    public string Name { get; set; }

//    public string ExtraInfo { get; set; }
//    public string Image { get; set; }
//    public string Backdrop { get; set; }
//}

public class WatchableVisualMedia
{
    [FirestoreProperty("id")]
    public int Id { get; set; }

    [FirestoreDocumentId]
    public string FirestoreId { get; set; }

    [FirestoreProperty("name")]
    public string Name { get; set; }

    //[FirestoreIgnore] // Tell Firestore NOT to map this directly
    public MediaType MediaType { get; set; }

    // 2. This is what Firestore reads/writes
    [FirestoreProperty("mediaType")]
    public long MediaTypeInternal
    {
        get => (long)MediaType;
        set => MediaType = (MediaType)value; // Manually cast the Long back to Enum
    }

    [FirestoreProperty("extraInfo")]
    public string ExtraInfo { get; set; }

    [FirestoreProperty("image")]
    public string Image { get; set; }
    [FirestoreProperty("backdrop")]
    public string Backdrop { get; set; }

    [FirestoreProperty("tmdbRating")]
    public string TmdbRating { get; set; }
    //public bool ContainsTrailer { get; set; }
    public int SeasonNumber { get; set; }
    public int EpisodeNumber { get; set; }
    public int SeriesId { get; set; }
    public string SeriesName { get; set; }
    //public string SeriesBackdrop { get; set; }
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