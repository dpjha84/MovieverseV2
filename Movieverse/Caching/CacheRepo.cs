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
    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> similarMovies =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.MovieIdToSimilarMovies));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> similarSeries =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.SeriesIdToSimilarSeries));

    private static readonly Lazy<Cache<List<WatchableVisualMedia>>> all = new(() =>
        new Cache<List<WatchableVisualMedia>>("Default"));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> movieVideos =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.MovieIdToVideos));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> seriesVideos =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.SeriesIdToVideos));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> movieCast =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.MovieIdToCast));

    private static readonly Lazy<Cache<string>> mediaImdbRating = new(() => new Cache<string>("MediaImdbRating"));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> seriesCast =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.SeriesIdToCast));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> castMovies =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.PersonIdToMovies));

    private static readonly Lazy<Cache<IEnumerable<WatchableVisualMedia>>> castImages =
        new(() => new Cache<IEnumerable<WatchableVisualMedia>>(CacheType.PersonIdToImages));

    private static readonly Lazy<Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>> homePage =
        new(() => new Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>(CacheType.HomePage));

    private static readonly Lazy<Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>> seriesPage =
        new(() => new Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>>(CacheType.SeriesPage));

    private static readonly Lazy<Cache<MovieDetailPageMedia>> movieDetailsData =
        new(() => new Cache<MovieDetailPageMedia>("MovieDetailsData"));

    //private static readonly Lazy<Cache<MovieDetailPageMedia>> movieSummaryData = new(() => new Cache<MovieDetailPageMedia>("MovieSummaryData"));
    private static readonly Lazy<Cache<Movie>> movieSummaryData2 = new(() => new Cache<Movie>("MovieSummaryData"));
    private static readonly Lazy<Cache<TvSeason>> seasonSummaryData = new(() => new Cache<TvSeason>("SeasonSummaryData"));
    private static readonly Lazy<Cache<TvShow>> tvShowSummaryData = new(() => new Cache<TvShow>("TvShowSummaryData"));

    private static readonly Lazy<Cache<SeriesDetailPageMedia>> seriesSummaryData =
        new(() => new Cache<SeriesDetailPageMedia>("SeriesSummaryData"));

    //private static readonly Lazy<Cache<PersonDetailPageMedia>> personSummaryData = new(() => new Cache<PersonDetailPageMedia>("PersonSummaryData"));
    private static readonly Lazy<Cache<SeriesDetailPageMedia>> seriesDetailsData =
        new(() => new Cache<SeriesDetailPageMedia>("SeriesDetailData"));

    //private static readonly Lazy<Cache<PersonDetailPageMedia>> personDetailsData = new(() => new Cache<PersonDetailPageMedia>("PersonDetailsData"));
    private static readonly Lazy<Cache<Person>> personDetailsData = new(() => new Cache<Person>("PersonDetailsData"));

    //public static Cache<Dictionary<string, string>> Summary => summary.Value;
    //public static Cache<IEnumerable<ReviewResult>> Reviews => reviews.Value;
    public static Cache<IEnumerable<WatchableVisualMedia>> SimilarMovies => similarMovies.Value;
    public static Cache<IEnumerable<WatchableVisualMedia>> SimilarSeries => similarSeries.Value;
    public static Cache<IEnumerable<WatchableVisualMedia>> MovieCast => movieCast.Value;
    public static Cache<IEnumerable<WatchableVisualMedia>> SeriesCast => seriesCast.Value;

    public static Cache<IEnumerable<WatchableVisualMedia>> CastMovies => castMovies.Value;
    public static Cache<IEnumerable<WatchableVisualMedia>> CastImages => castImages.Value;

    public static Cache<List<WatchableVisualMedia>> Default => all.Value;

    public static Cache<IEnumerable<WatchableVisualMedia>> MovieVideos => movieVideos.Value;
    public static Cache<string> MediaImdbRating => mediaImdbRating.Value;

    public static Cache<IEnumerable<WatchableVisualMedia>> SeriesVideos => seriesVideos.Value;

    //public static Cache<MovieDetailPageMedia> MovieSummary => movieSummaryData.Value;
    public static Cache<Movie> MovieSummary => movieSummaryData2.Value;
    public static Cache<TvSeason> TvSeasonSummary => seasonSummaryData.Value;
    public static Cache<TvShow> TvShowSummary => tvShowSummaryData.Value;

    //public static Cache<PersonDetailPageMedia> PersonSummary => personSummaryData.Value;
    public static Cache<SeriesDetailPageMedia> SeriesSummary => seriesSummaryData.Value;

    // Caches for different type of pages
    //public static Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>> HomePage => homePage.Value;
    //public static Cache<IEnumerable<IEnumerable<WatchableVisualMedia>>> SeriesPage => seriesPage.Value;
    //public static Cache<MovieDetailPageMedia> MovieDetails => movieDetailsData.Value;
    public static Cache<Person> PersonDetails => personDetailsData.Value;
    //public static Cache<SeriesDetailPageMedia> SeriesDetails => seriesDetailsData.Value;
}