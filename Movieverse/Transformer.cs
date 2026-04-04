using Movieverse.Models;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.TvShows;
using Video = TMDbLib.Objects.General.Video;
using Movie = TMDbLib.Objects.Movies.Movie;

namespace Movieverse;

public class Transformer
{
    public static Transformer Instance { get; } = new();

    // ── Image helpers — delegated to shared MediaMapper ────────────────────────
    private static string Img(ImageType t, string p) => MediaMapper.Img(t, p);
    private static string Backdrop(string p, bool highRes = false) => MediaMapper.Backdrop(p, highRes);
    private static string Rating(double v) => MediaMapper.Rating(v);

    // ── Trending — mixed Movie + TV from SearchBase ────────────────────────────

    public List<WatchableVisualMedia> ToMediaList(List<SearchBase> media, bool showDescription = false)
        => media
            .Where(x => x.MediaType != TMDbLib.Objects.General.MediaType.Person)
            .Select(x => new WatchableVisualMedia
            {
                Id = x.Id,
                MediaType = x.MediaType == TMDbLib.Objects.General.MediaType.Movie ? MediaType.Movie : MediaType.Tv,
                Name = GetMediaName(x),
                Image = GetPosterSource(x),
                Backdrop = GetBackdropSource(x),    // w1280
                TmdbRating = GetTmdbRating(x),
                ExtraInfo = GetExtraInfo(x, showDescription)
            }).ToList();

    public string GetMediaName(SearchBase x) => x switch
    {
        SearchMovie movie => movie.Title ?? movie.OriginalTitle,
        SearchTv tv => tv.Name,
        _ => ""
    };

    // Kept for any external callers
    public string GetImageSource(SearchBase x, ImageType imageType)
        => imageType == ImageType.Poster ? GetPosterSource(x) : GetBackdropSource(x);

    private static string GetPosterSource(SearchBase x) => x switch
    {
        SearchMovie movie => Img(ImageType.Poster, movie.PosterPath),
        SearchTv tv => Img(ImageType.Poster, tv.PosterPath),
        _ => ""
    };

    private static string GetBackdropSource(SearchBase x, bool highRes = false) => x switch
    {
        SearchMovie movie => Backdrop(movie.BackdropPath, highRes),
        SearchTv tv => Backdrop(tv.BackdropPath, highRes),
        _ => ""
    };

    private static string GetTmdbRating(SearchBase x) => x switch
    {
        SearchMovie m => Rating(m.VoteAverage),
        SearchTv tv => Rating(tv.VoteAverage),
        _ => ""
    };

    private static string GetExtraInfo(SearchBase x, bool showDescription = false)
    {
        if (!showDescription) return "";
        return x switch
        {
            SearchMovie m => m.ReleaseDate.HasValue ? m.ReleaseDate.Value.Year.ToString() : "",
            SearchTv tv => tv.FirstAirDate.HasValue ? tv.FirstAirDate.Value.Year.ToString() : "",
            _ => ""
        };
    }

    // ── Videos ────────────────────────────────────────────────────────────────

    public List<WatchableVisualMedia> ToMediaList(List<Video> media, bool showDescription = false)
        => media
            .Where(m => m.Site.Equals("YouTube", StringComparison.OrdinalIgnoreCase)
                     && (m.Type.Equals("Teaser", StringComparison.OrdinalIgnoreCase)
                      || m.Type.Equals("Trailer", StringComparison.OrdinalIgnoreCase)))
            .Select(x => new WatchableVisualMedia
            {
                ExtraInfo = x.Name,
                Name = x.Key,
                MediaType = MediaType.Video,
                Image = $"https://i.ytimg.com/vi/{x.Key}/mqdefault.jpg"
            }).ToList();

    // ── People ────────────────────────────────────────────────────────────────

    public List<WatchableVisualMedia> ToMediaList(IEnumerable<PersonResult> media)
        => media.Select(x => new WatchableVisualMedia
        {
            Id = x.id,
            MediaType = MediaType.People,
            Name = x.name,
            Image = Img(ImageType.Profile, x.profile_path),
            TmdbRating = ""
        }).ToList();

    // ── Series list ───────────────────────────────────────────────────────────

    public List<WatchableVisualMedia> ToMediaList(IEnumerable<SeriesResult> media)
        => media.Select(x => new WatchableVisualMedia
        {
            Id = x.id,
            MediaType = MediaType.Tv,
            Name = x.name,
            Image = Img(ImageType.Poster, x.poster_path),
            Backdrop = Backdrop(x.backdrop_path),   // w1280
            TmdbRating = Rating(x.vote_average)
        }).ToList();

    // ── Detail pages — original quality ───────────────────────────────────────

    public SeriesDetailPageMedia ToMedia(SeriesDetailResult x)
        => new()
        {
            Id = x.id,
            MediaType = MediaType.Tv,
            Overview = x.overview,
            OriginalLanguage = AppConstants.LanguageMap1.TryGetValue(x.original_language, out var lang)
                ? lang : x.original_language,
            Image = Img(ImageType.Poster, x.poster_path),
            Backdrop = Backdrop(x.backdrop_path, highRes: true),     // original
            Name = x.name ?? x.original_name,
            Genres = x.genres,
            Tagline = x.tagline,
            Seasons = x.seasons,
            LastEpisodeToAir = x.last_episode_to_air
        };

    public WatchableVisualMedia ToWatchableVisualMedia(Movie x)
        => new()
        {
            Id = x.Id,
            MediaType = MediaType.Movie,
            Name = x.Title,
            Image = Img(ImageType.Poster, x.PosterPath),
            Backdrop = Backdrop(x.BackdropPath, highRes: true),      // original
            TmdbRating = Rating(x.VoteAverage)
        };

    public WatchableVisualMedia ToWatchableVisualMedia(TvShow x)
        => new()
        {
            Id = x.Id,
            MediaType = MediaType.Tv,
            Name = x.Name,
            Image = Img(ImageType.Poster, x.PosterPath),
            Backdrop = Backdrop(x.BackdropPath, highRes: true),      // original
            TmdbRating = Rating(x.VoteAverage)
        };

    public WatchableVisualMedia ToWatchableVisualMedia(Person x)
        => new()
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = Img(ImageType.Profile, x.ProfilePath)
        };
}