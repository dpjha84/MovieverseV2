using Movieverse.Models;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.TvShows;

namespace Movieverse.Caching;

public enum CacheType
{
    HomePage, // key: homePage_IN_he, homePage_US_en
    SeriesPage, // key: seriesPage_IN_he, homepage_US_en

    MovieIdToMovieDetails, // key: movieId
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

    // 1. Define Lazy fields for all your cache categories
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

    public CacheRepo(ILocalCache localCache)
    {
        _localCache = localCache;

        // 2. Initialize all Lazy instances with the localCache dependency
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
    }

    // 3. Public Properties to access the Caches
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
}
