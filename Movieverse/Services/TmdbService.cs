using Movieverse.Caching;
using Movieverse.Models;
using System.Net.Http.Json;
using TMDbLib.Client;
using TMDbLib.Objects.Discover;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.Trending;
using TMDbLib.Objects.TvShows;
using MediaType = Movieverse.Models.MediaType;
using TSMovie = TMDbLib.Objects.Search.SearchMovie;

namespace Movieverse.Services;

//public interface ICacheService
//{
//    Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory);
//}

//public interface IAppConfig
//{
//    string Lang { get; }
//    string Reg { get; }
//}

//public class RealCacheService : ICacheService
//{
//    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory)
//    {
//        return await CacheRepo.Default.GetOrCreateAsync(key, factory);
//    }
//}

//public class RealAppConfig : IAppConfig
//{
//    public string Lang => _settingsService.LangCode;
//    public string Reg => _settingsService.RegionCode;
//}


public class TmdbService
{
    public static string ApiKey => Environment.GetEnvironmentVariable("TMDB_API_KEY") ?? "967abbed236b6e3d97da4ced26b2199c";

    private readonly HttpClient _httpClient;
    private readonly OClient _oClient;
    private readonly TMDbClient _tClient;
    private readonly ISettingsService _settingsService;
    //private readonly ICacheService _cache;
    //private readonly IAppConfig _config;
    private readonly Func<TSMovie, bool> filterNoise;
    CacheRepo _cacheRepo;

    // Fixed constructor name to match class name
    public TmdbService(OClient oClient, TMDbClient tClient, IHttpClientFactory httpClientFactory, CacheRepo cacheRepo, ISettingsService settingsService
        //ICacheService cache,
        //IAppConfig config
        )
    {
        _oClient = oClient ?? throw new ArgumentNullException(nameof(oClient));
        _tClient = tClient ?? throw new ArgumentNullException(nameof(tClient));
        //_cache = cache;
        //_config = config;
        _httpClient = httpClientFactory?.CreateClient("tmdb") ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _cacheRepo = cacheRepo;
        _settingsService = settingsService;

        filterNoise = x => x.GenreIds?.Count > 0 && x is { PosterPath: not null, ReleaseDate: not null };
    }

    public void ResetInitialization()
    {
        _isInitialized = false;
        _initTask = null;
    }

    // Properties for UI data
    public List<WatchableVisualMedia> TrendingMovies { get; private set; } = new();
    public List<WatchableVisualMedia> NowPlayingMovies { get; private set; } = new();
    public List<WatchableVisualMedia> UpcomingMovies { get; private set; } = new();
    public List<WatchableVisualMedia> TopRatedMovies { get; private set; } = new();
    public List<WatchableVisualMedia> PopularMovies { get; private set; } = new();
    public List<WatchableVisualMedia> PopularPeople { get; private set; } = new();
    public List<WatchableVisualMedia> TvShowsOnTheAir { get; private set; } = new();
    public List<WatchableVisualMedia> TvShowsAiringToday { get; private set; } = new();
    public List<WatchableVisualMedia> NetflixOriginals { get; private set; } = new();
    public List<WatchableVisualMedia> AmazonOriginals { get; private set; } = new();
    public List<WatchableVisualMedia> PopularTvShows { get; private set; } = new();
    public List<WatchableVisualMedia> TopRatedTvShows { get; private set; } = new();
    public List<WatchableVisualMedia> Genres { get; private set; } = new();
    public List<WatchableVisualMedia> NowPlayingMoviesTrailers { get; private set; } = new();
    public List<WatchableVisualMedia> UpcomingMoviesTrailers { get; private set; } = new();

    private Task _initTask;
    private bool _isInitialized;

    public async Task Init(bool forceRefresh = false)
    {
        // If we are already initialized and don't want a force refresh, return immediately
        if (_isInitialized && !forceRefresh)
            return;

        // If an initialization is already in progress, wait for that same task
        if (_initTask != null && !forceRefresh)
        {
            await _initTask;
            return;
        }

        // Start the initialization process
        _initTask = InternalInit();
        await _initTask;
    }

    private async Task InternalInit()
    {
        // Wrapper to catch individual fetch errors
        Task<List<WatchableVisualMedia>> Safe(Func<Task<List<WatchableVisualMedia>>> f) => Task.Run(async () =>
        {
            try { return await f() ?? new List<WatchableVisualMedia>(); }
            catch { return new List<WatchableVisualMedia>(); }
        });

        var trendingTask = Safe(() => GetTrendingAsync());
        var nowPlayingTask = Safe(() => GetNowPlayingMoviesAsync());
        var upcomingTask = Safe(() => GetUpcomingMoviesAsync());
        var topRatedTask = Safe(() => GetTopRatedMoviesAsync());
        var popularMoviesTask = Safe(() => GetPopularMoviesAsync());
        var popularPeopleTask = Safe(() => GetPopularPeopleAsync());
        var onAirTask = Safe(() => GetTvShowsOnTheAirAsync());
        var netflixTask = Safe(() => GetNetflixOriginalsAsync());
        var primeTask = Safe(() => GetAmazonOriginalsAsync());
        var popularTvTask = Safe(() => GetTvShowsPopularAsync());
        var topRatedTvTask = Safe(() => GetTvShowsTopRatedAsync());
        var genresTask = Safe(() => GetMovieGenresAsync());

        await Task.WhenAll(trendingTask, nowPlayingTask, upcomingTask, topRatedTask, popularMoviesTask,
                           popularPeopleTask, onAirTask, netflixTask, primeTask, popularTvTask,
                           topRatedTvTask, genresTask);

        TrendingMovies = await trendingTask;
        NowPlayingMovies = await nowPlayingTask;
        UpcomingMovies = await upcomingTask;
        TopRatedMovies = await topRatedTask;
        PopularMovies = await popularMoviesTask;
        PopularPeople = await popularPeopleTask;
        TvShowsOnTheAir = await onAirTask;
        TvShowsAiringToday = await onAirTask;
        NetflixOriginals = await netflixTask;
        AmazonOriginals = await primeTask;
        PopularTvShows = await popularTvTask;
        TopRatedTvShows = await topRatedTvTask;
        Genres = await genresTask;

        _isInitialized = true;
    }

    // 3. Ensure your InitTrailers uses them correctly
    public async Task InitTrailers()
    {
        // Fetch both trailer sets in parallel to save time
        var nowPlayingTask = GetNowPlayingTrailersAsync();
        var upcomingTask = GetUpcomingTrailersAsync();

        await Task.WhenAll(nowPlayingTask, upcomingTask);

        NowPlayingMoviesTrailers = await nowPlayingTask;
        UpcomingMoviesTrailers = await upcomingTask;
    }

    public async Task<List<WatchableVisualMedia>> GetTrendingAsync(int page = 1)
    {
        try
        {
            var data = await _cacheRepo.Default.GetOrCreateAsync($"trendingAll-{page}",
                async () =>
                {
                    var movies = await _tClient.GetTrendingAllAsync(TimeWindow.Day, page);
                    return Transformer.Instance.ToMediaList(movies.Results).ToList();
                });
            return data.Shuffle().Take(8).OrderByDescending(x => x.TmdbRating).ToList();
        }
        catch (Exception ex)
        {
            // Skip reporting transient network connectivity errors to Sentry — these are
            // expected when the device has no internet access at startup and are not bugs.
            if (ex is not HttpRequestException && ex.InnerException is not Java.Net.ConnectException)
            {
                try { SentryHelper.SendException(ex); } catch { }
            }
            return new List<WatchableVisualMedia>();
        }
    }

    public async Task<List<WatchableVisualMedia>> GetNowPlayingMoviesAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"now_playing-{_settingsService.RegionCode}-all-{page}"
            : $"now_playing-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                SearchContainer<TSMovie> result;
                if (_settingsService.LangCode == null)
                {
                    result = await _tClient.GetMovieNowPlayingListAsync(region: _settingsService.RegionCode, page: page);
                }
                else
                {
                    var movies = _tClient.DiscoverMoviesAsync();
                    movies.WhereReleaseDateIsInRegion(_settingsService.RegionCode);
                    movies.WhereOriginalLanguageIs(_settingsService.LangCode);
                    var today = DateTime.UtcNow;
                    movies.WherePrimaryReleaseDateIsAfter(today.AddDays(-15));
                    movies.WherePrimaryReleaseDateIsBefore(today.AddDays(5));
                    movies.OrderBy(DiscoverMovieSortBy.PrimaryReleaseDateDesc);
                    result = await movies.Query(page);
                }
                if (result?.Results == null)
                    return new List<WatchableVisualMedia>();

                var data = result.Results.Where(filterNoise).ToMediaList(true);
                return data;
            });
    }

    public async Task<List<WatchableVisualMedia>> GetNowPlayingTrailersAsync(int page = 1)
    {
        var movies = await GetNowPlayingMoviesAsync(page);
        var trailers = new List<WatchableVisualMedia>();
        foreach (var movie in movies)
        {
            var movieDetails = await GetMovieAsync(movie.Id);
            if (movieDetails?.Videos?.Results != null && movieDetails.Videos.Results.Any())
            {
                var t = Transformer.Instance.ToMediaList(movieDetails.Videos.Results).FirstOrDefault();
                if (t != null) trailers.Add(t);
            }
        }
        return trailers;
    }
    public async Task<List<WatchableVisualMedia>> GetUpcomingTrailersAsync(int page = 1)
    {
        var movies = await GetUpcomingMoviesAsync(page);
        var trailers = new List<WatchableVisualMedia>();
        foreach (var movie in movies)
        {
            var movieDetails = await GetMovieAsync(movie.Id);
            if (movieDetails?.Videos?.Results != null && movieDetails.Videos.Results.Any())
            {
                var t = Transformer.Instance.ToMediaList(movieDetails.Videos.Results).FirstOrDefault();
                if (t != null) trailers.Add(t);
            }
        }
        return trailers;
    }

    public async Task<List<WatchableVisualMedia>> GetUpcomingMoviesAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"upcoming-{_settingsService.RegionCode}-all-{page}"
            : $"upcoming-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                SearchContainer<TSMovie> result;
                if (_settingsService.LangCode == null)
                {
                    result = await _tClient.GetMovieUpcomingListAsync(region: _settingsService.RegionCode, page: page);
                }
                else
                {
                    var movies = _tClient.DiscoverMoviesAsync();
                    if (_settingsService.LangCode != null)
                        movies.WhereOriginalLanguageIs(_settingsService.LangCode);
                    movies.WhereReleaseDateIsInRegion(_settingsService.RegionCode);
                    var today = DateTime.UtcNow;
                    movies.WherePrimaryReleaseDateIsAfter(today.AddDays(6));
                    movies.OrderBy(DiscoverMovieSortBy.PrimaryReleaseDate);
                    result = await movies.Query(page);
                }
                if (result?.Results == null)
                    return new List<WatchableVisualMedia>();

                return result.Results.Where(filterNoise).ToMediaList(true);
            });
    }
    public async Task<List<WatchableVisualMedia>> GetMovieGenresAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync("movieGenres",
            async () =>
            {
                var genres = await _tClient.GetMovieGenresAsync();
                // convert genres to List<WatchableVisualMedia>
                return genres.Select(x => new WatchableVisualMedia
                {
                    Id = x.Id,
                    Name = x.Name,
                    MediaType = MediaType.Genre
                }).ToList();

            });
    }
    public async Task<List<WatchableVisualMedia>> GetTvGenresAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync("tvGenres",
            async () =>
            {
                var genres = await _tClient.GetTvGenresAsync();
                return genres.Select(x => new WatchableVisualMedia
                {
                    Id = x.Id,
                    Name = x.Name,
                    MediaType = MediaType.Genre
                }).ToList();
            });
    }

    public async Task<List<WatchableVisualMedia>> DiscoverMoviesAsync(int genreId, int startYear = 0, int endYear = 0, string lang = null, int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"discoverMovies-{genreId}-{startYear}-{endYear}-{lang}-{page}",
            async () =>
            {
                var movies = _tClient.DiscoverMoviesAsync();
                // convert startYear and endYear to DateTimes
                if (startYear != 0)
                    movies.WherePrimaryReleaseDateIsAfter(new DateTime(startYear, 1, 1));
                if (endYear != 0)
                    movies.WherePrimaryReleaseDateIsBefore(new DateTime(endYear, 12, 31));
                movies.IncludeWithAnyOfGenre(new List<int> { genreId });
                if (lang != null)
                    movies.WhereOriginalLanguageIs(lang);
                movies.OrderBy(DiscoverMovieSortBy.PopularityDesc);
                var items = await movies.Query(page);
                if (items?.Results == null) return new List<WatchableVisualMedia>();
                return items.Results.ToMediaList();
            });
    }
    public async Task<List<WatchableVisualMedia>> DiscoverTvShowsAsync(int startYear, int endYear, int genreId, string lang, int page = 1)
    {
        var tvs = _tClient.DiscoverTvShowsAsync();
        tvs.WhereFirstAirDateIsAfter(new DateTime(startYear, 1, 1));
        tvs.WhereFirstAirDateIsBefore(new DateTime(endYear, 12, 31));
        tvs.WhereGenresInclude(new List<int> { genreId });
        tvs.WhereOriginalLanguageIs(lang);
        tvs.OrderBy(DiscoverTvShowSortBy.PopularityDesc);
        var items = await tvs.Query(page);
        if (items?.Results == null) return new List<WatchableVisualMedia>();
        return items.Results.ToMediaList();
    }

    public async Task<List<WatchableVisualMedia>> GetPopularMoviesAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"popularMovies-{page}",
            async () =>
            {
                var items = await _tClient.GetMoviePopularListAsync(page: page);
                if (items == null) return new List<WatchableVisualMedia>();
                return items.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetTopRatedMoviesAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"topRatedMovies-{page}",
            async () =>
            {
                var items = await _tClient.GetMovieTopRatedListAsync(page: page);
                if (items == null) return new List<WatchableVisualMedia>();
                return items.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetPopularPeopleAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"popularPeople-{page}",
            async () =>
            {
                var items = await _tClient.GetPersonPopularListAsync(page);
                if (items == null) return new List<WatchableVisualMedia>();
                return items.ToMediaList();
            });
    }

    public async Task<Person> GetPersonAsync(int personId)
    {
        return await _cacheRepo.PersonDetails.GetOrCreateAsync($"{personId}_personSummary", async () =>
            await _tClient.GetPersonAsync(personId,
                PersonMethods.Images
                | PersonMethods.MovieCredits
                | PersonMethods.TvCredits));
    }

    public async Task<Movie> GetMovieAsync(int movieId)
    {
        return await _cacheRepo.MovieSummary.GetOrCreateAsync($"{movieId}_movieSummary", async () =>
            await _tClient.GetMovieAsync(movieId,
                MovieMethods.Credits
                | MovieMethods.Images
                | MovieMethods.Similar
                | MovieMethods.Videos
                | MovieMethods.Recommendations
                | MovieMethods.ExternalIds
                | MovieMethods.WatchProviders));
    }

    public async Task<SearchContainer<SearchBase>> SearchMovies(string query, int page = 1)
    {
        var items = await _tClient.SearchMultiAsync(query, page);
        return items;
    }

    public async Task<TvSeason> GetSeason(int showId, int seasonNumber)
    {
        return await _cacheRepo.TvSeasonSummary.GetOrCreateAsync($"{showId}_tvSeasonSummary_{seasonNumber}", async () =>
        {
            var season = await _tClient.GetTvSeasonAsync(showId, seasonNumber, TvSeasonMethods.Credits
                                                                  | TvSeasonMethods.Images
                                                                  | TvSeasonMethods.Videos
                                                                  | TvSeasonMethods.Images);
            return season;
        });
    }

    public async Task<TvShow> GetTvShow(int mediaId)
    {
        return await _cacheRepo.TvShowSummary.GetOrCreateAsync($"{mediaId}_tvSeasonSummary", async () =>
        {
            var tv = await _tClient.GetTvShowAsync(mediaId, TvShowMethods.Credits
                                                            | TvShowMethods.Recommendations
                                                            | TvShowMethods.Similar
                                                            | TvShowMethods.Videos
                                                            | TvShowMethods.WatchProviders | TvShowMethods.ExternalIds);

            tv.PosterPath = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), tv.PosterPath);
            tv.BackdropPath = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), tv.BackdropPath);
            return tv;
        });


    }

    public async Task<string> GetImdbRating(string imdbId)
    {
        if (string.IsNullOrWhiteSpace(imdbId)) return "";
        return await _cacheRepo.MediaImdbRating.GetOrCreateAsync($"{imdbId}_imdbRating",
            async () =>
            {
                var item = _oClient.GetItem(imdbId);
                if (item != null && item.Ratings.Count > 0)
                {
                    var rating = item.Ratings?[0].Value.Replace("/10", "");
                    return rating;
                }
                return "";
            });
    }
    public async Task<List<WatchableVisualMedia>> GetNetflixOriginalsAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"netflix_originals-{_settingsService.RegionCode}-all-{page}"
            : $"netflix_originals-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                var tvs = _tClient.DiscoverTvShowsAsync();
                tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
                tvs.WhereNetworksInclude(new List<int> { 213 });
                tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
                var items = await tvs.Query(page);
                if (items == null) return new List<WatchableVisualMedia>();
                return items.Results.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetAmazonOriginalsAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"prime_videos-{_settingsService.RegionCode}-all-{page}"
            : $"prime_videos-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                var tvs = _tClient.DiscoverTvShowsAsync();
                tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
                tvs.WhereNetworksInclude(new List<int> { 1024 });
                tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
                var items = await tvs.Query(page);
                if (items == null) return new List<WatchableVisualMedia>();
                return items.Results.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetTvShowsAiringTodayAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_airing_today-{_settingsService.RegionCode}-all-{page}"
            : $"tv_airing_today-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                var tvs = _tClient.DiscoverTvShowsAsync();
                tvs.WhereAirDateIsAfter(DateTime.Now);
                tvs.WhereAirDateIsBefore(DateTime.Now.AddDays(1));
                tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
                tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
                var items = await tvs.Query(page);
                if (items?.Results == null) return new List<WatchableVisualMedia>();
                return items.Results.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetTvShowsOnTheAirAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_on_air-{_settingsService.RegionCode}-all-{page}"
            : $"tv_on_air-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                var tvs = _tClient.DiscoverTvShowsAsync();
                tvs.WhereAirDateIsAfter(DateTime.Now.Subtract(TimeSpan.FromHours(1)));
                tvs.WhereAirDateIsBefore(DateTime.Now.AddHours(1));
                tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
                tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
                var items = await tvs.Query(page);
                if (items == null) return new List<WatchableVisualMedia>();
                return items.Results.ToMediaList();
            });
    }
    public async Task<List<WatchableVisualMedia>> GetTvShowsPopularAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_popular-{_settingsService.RegionCode}-all-{page}"
            : $"tv_popular-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                var tvs = _tClient.DiscoverTvShowsAsync();
                tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
                tvs.OrderBy(DiscoverTvShowSortBy.PopularityDesc);
                var items = await tvs.Query(page);
                if (items?.Results == null) return new List<WatchableVisualMedia>();
                return items.Results.ToMediaList();
            });
    }
    public async Task<List<WatchableVisualMedia>> GetTvShowsTopRatedAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_top_rated-{_settingsService.RegionCode}-all-{page}"
            : $"tv_top_rated-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                var data = await _tClient.GetTvShowListAsync(TvShowListType.TopRated, page);
                if (data == null) return new List<WatchableVisualMedia>();
                return data.Results.ToMediaList();
            });
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetTrailersAsync(int id)
    {
        return await _cacheRepo.MovieVideos.GetOrCreateAsync($"{id}_movieTrailers",
            async () =>
            {
                var videosWrapper = await _httpClient.GetFromJsonAsync<VideosWrapper>(
                    $"{TmdbUrls.Trailers(id)}&api_key={ApiKey}");

                if (videosWrapper?.results == null || videosWrapper.results.Length == 0)
                    return new List<WatchableVisualMedia>();

                return videosWrapper.results
                    .Where(v => v.site?.Equals("YouTube", StringComparison.OrdinalIgnoreCase) == true
                                && (v.type?.Equals("Teaser", StringComparison.OrdinalIgnoreCase) == true || v.type?.Equals("Trailer", StringComparison.OrdinalIgnoreCase) == true))
                    .Select(x => new WatchableVisualMedia
                    {
                        ExtraInfo = x.name,
                        Name = x.key,
                        MediaType = MediaType.Video,
                        Image = x.Thumbnail
                    })
                    .ToList();
            });
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetSeriesTrailersAsync(int id)
    {
        return await _cacheRepo.SeriesVideos.GetOrCreateAsync($"{id}_seriesTrailers",
            async () =>
            {
                var videosWrapper = await _httpClient.GetFromJsonAsync<VideosWrapper>(
                    $"{TmdbUrls.SeriesTrailers(id)}&api_key={ApiKey}");

                if (videosWrapper?.results == null || videosWrapper.results.Length == 0)
                    return new List<WatchableVisualMedia>();

                return videosWrapper.results
                    .Where(v => v.site?.Equals("YouTube", StringComparison.OrdinalIgnoreCase) == true
                                && (v.type?.Equals("Teaser", StringComparison.OrdinalIgnoreCase) == true || v.type?.Equals("Trailer", StringComparison.OrdinalIgnoreCase) == true))
                    .Select(x => new WatchableVisualMedia
                    {
                        ExtraInfo = x.name,
                        Name = x.key,
                        MediaType = MediaType.Video,
                        Image = x.Thumbnail
                    })
                    .ToList();
            });
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetCastImages(int personId)
    {
        return await _cacheRepo.CastImages.GetOrCreateAsync($"{personId}_personImages", async () =>
        {
            var images = await _tClient.GetPersonImagesAsync(personId);
            if (images?.Profiles == null) return new List<WatchableVisualMedia>();

            var data = images.Profiles.ToMediaList();
            return data;
        });
    }
}