using Movieverse.Models;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.TvShows;

namespace Movieverse.Caching;

public enum CacheType
{
    HomePage,
    SeriesPage,

    MovieIdToMovieDetails,
    MovieIdToMovieOverview,
    MovieIdToSimilarMovies,
    MovieIdToVideos,
    MovieIdToCast,
    MovieIdToMovieDetailPage,

    SeriesIdToSeriesDetails,
    SeriesIdToSimilarSeries,
    SeriesIdToVideos,
    SeriesIdToCast,
    SeriesIdToSeriesDetailPage,

    PersonIdToMovies,
    PersonIdToSeries,
    PersonIdToImages
}

public class CacheRepo
{
    private readonly ILocalCache _localCache;

    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _similarMovies;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _similarSeries;
    private readonly Lazy<Cache<List<WatchableVisualMedia>>> _default;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _movieVideos;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _seriesVideos;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _movieCast;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _seriesCast;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _castMovies;
    private readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> _castImages;
    private readonly Lazy<Cache<string>> _mediaImdbRating;
    private readonly Lazy<Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>> _homePage;
    private readonly Lazy<Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>> _seriesPage;
    private readonly Lazy<Cache<MovieDetailPageMedia>> _movieDetailsData;
    private readonly Lazy<Cache<Movie>> _movieSummary;
    private readonly Lazy<Cache<TvSeason>> _seasonSummary;
    private readonly Lazy<Cache<TvShow>> _tvShowSummary;
    private readonly Lazy<Cache<SeriesDetailPageMedia>> _seriesSummary;
    private readonly Lazy<Cache<SeriesDetailPageMedia>> _seriesDetails;
    private readonly Lazy<Cache<Person>> _personDetails;

    // Stores enrichment fields (provider, future fields) per media item.
    // Uses WatchableVisualMedia directly — no separate EnrichedMediaData class needed.
    // Only enrichment fields (TopProvider*, IsWatchable etc.) are meaningful here;
    // other fields like Name/Image are ignored when stamping back to live objects.
    // 7-day expiry — provider availability changes slowly.
    private readonly Lazy<Cache<WatchableVisualMedia>> _enrichedMedia;

    public CacheRepo(ILocalCache localCache)
    {
        _localCache = localCache;

        _similarMovies = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.MovieIdToSimilarMovies.ToString()));
        _similarSeries = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.SeriesIdToSimilarSeries.ToString()));
        _default = new(() => new Cache<List<WatchableVisualMedia>>(_localCache, "Default"));
        _movieVideos = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.MovieIdToVideos.ToString()));
        _seriesVideos = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.SeriesIdToVideos.ToString()));
        _movieCast = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.MovieIdToCast.ToString()));
        _seriesCast = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.SeriesIdToCast.ToString()));
        _castMovies = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.PersonIdToMovies.ToString()));
        _castImages = new(() => new Cache<IEnumerable<WatchableVisualMedia>>(_localCache, CacheType.PersonIdToImages.ToString()));
        _mediaImdbRating = new(() => new Cache<string>(_localCache, "MediaImdbRating"));
        _homePage = new(() => new Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>(_localCache, CacheType.HomePage.ToString()));
        _seriesPage = new(() => new Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>(_localCache, CacheType.SeriesPage.ToString()));
        _movieDetailsData = new(() => new Cache<MovieDetailPageMedia>(_localCache, "MovieDetailsData"));
        _movieSummary = new(() => new Cache<Movie>(_localCache, "MovieSummaryData"));
        _seasonSummary = new(() => new Cache<TvSeason>(_localCache, "SeasonSummaryData"));
        _tvShowSummary = new(() => new Cache<TvShow>(_localCache, "TvShowSummaryData"));
        _seriesSummary = new(() => new Cache<SeriesDetailPageMedia>(_localCache, "SeriesSummaryData"));
        _seriesDetails = new(() => new Cache<SeriesDetailPageMedia>(_localCache, "SeriesDetailData"));
        _personDetails = new(() => new Cache<Person>(_localCache, "PersonDetailsData"));
        _enrichedMedia = new(() => new Cache<WatchableVisualMedia>(_localCache, "EnrichedMediaData", expiryHours: 168));
    }

    // ── Public accessors ──────────────────────────────────────────────────────
    public Cache<IEnumerable<WatchableVisualMedia>> SimilarMovies => _similarMovies.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> SimilarSeries => _similarSeries.Value;
    public Cache<List<WatchableVisualMedia>> Default => _default.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> MovieVideos => _movieVideos.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> SeriesVideos => _seriesVideos.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> MovieCast => _movieCast.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> SeriesCast => _seriesCast.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> CastMovies => _castMovies.Value;
    public Cache<IEnumerable<WatchableVisualMedia>> CastImages => _castImages.Value;
    public Cache<string> MediaImdbRating => _mediaImdbRating.Value;
    public Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>> HomePage => _homePage.Value;
    public Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>> SeriesPage => _seriesPage.Value;
    public Cache<MovieDetailPageMedia> MovieDetails => _movieDetailsData.Value;
    public Cache<Movie> MovieSummary => _movieSummary.Value;
    public Cache<TvSeason> TvSeasonSummary => _seasonSummary.Value;
    public Cache<TvShow> TvShowSummary => _tvShowSummary.Value;
    public Cache<SeriesDetailPageMedia> SeriesSummary => _seriesSummary.Value;
    public Cache<SeriesDetailPageMedia> SeriesDetails => _seriesDetails.Value;
    public Cache<Person> PersonDetails => _personDetails.Value;

    /// <summary>
    /// Enrichment cache — stores a WatchableVisualMedia snapshot per media item
    /// containing only the enrichment fields (TopProvider*, future fields).
    /// 7-day expiry since provider availability changes slowly.
    /// </summary>
    public Cache<WatchableVisualMedia> EnrichedMedia => _enrichedMedia.Value;

    // ── Cache clear helpers ───────────────────────────────────────────────────

    /// <summary>
    /// Clears home-page list caches on manual refresh.
    /// Does NOT clear EnrichedMedia — provider data is still valid after refresh.
    /// </summary>
    public async Task ClearHomePageCachesAsync()
    {
        await Task.WhenAll(
            Default.ClearAsync(),
            HomePage.ClearAsync(),
            SeriesPage.ClearAsync()
        );
    }

    /// <summary>
    /// Clears every cache. Use on logout or region/language settings change.
    /// Includes EnrichedMedia since region change invalidates provider data.
    /// </summary>
    public async Task ClearAllAsync()
    {
        var tasks = new List<Task>();

        if (_similarMovies.IsValueCreated) tasks.Add(_similarMovies.Value.ClearAsync());
        if (_similarSeries.IsValueCreated) tasks.Add(_similarSeries.Value.ClearAsync());
        if (_default.IsValueCreated) tasks.Add(_default.Value.ClearAsync());
        if (_movieVideos.IsValueCreated) tasks.Add(_movieVideos.Value.ClearAsync());
        if (_seriesVideos.IsValueCreated) tasks.Add(_seriesVideos.Value.ClearAsync());
        if (_movieCast.IsValueCreated) tasks.Add(_movieCast.Value.ClearAsync());
        if (_seriesCast.IsValueCreated) tasks.Add(_seriesCast.Value.ClearAsync());
        if (_castMovies.IsValueCreated) tasks.Add(_castMovies.Value.ClearAsync());
        if (_castImages.IsValueCreated) tasks.Add(_castImages.Value.ClearAsync());
        if (_mediaImdbRating.IsValueCreated) tasks.Add(_mediaImdbRating.Value.ClearAsync());
        if (_homePage.IsValueCreated) tasks.Add(_homePage.Value.ClearAsync());
        if (_seriesPage.IsValueCreated) tasks.Add(_seriesPage.Value.ClearAsync());
        if (_movieDetailsData.IsValueCreated) tasks.Add(_movieDetailsData.Value.ClearAsync());
        if (_movieSummary.IsValueCreated) tasks.Add(_movieSummary.Value.ClearAsync());
        if (_seasonSummary.IsValueCreated) tasks.Add(_seasonSummary.Value.ClearAsync());
        if (_tvShowSummary.IsValueCreated) tasks.Add(_tvShowSummary.Value.ClearAsync());
        if (_seriesSummary.IsValueCreated) tasks.Add(_seriesSummary.Value.ClearAsync());
        if (_seriesDetails.IsValueCreated) tasks.Add(_seriesDetails.Value.ClearAsync());
        if (_personDetails.IsValueCreated) tasks.Add(_personDetails.Value.ClearAsync());
        if (_enrichedMedia.IsValueCreated) tasks.Add(_enrichedMedia.Value.ClearAsync());

        await Task.WhenAll(tasks);
    }
}