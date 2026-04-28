using Movieverse.Caching;
using Movieverse.Models;
using Newtonsoft.Json;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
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

//public class TmdbDateFixHandler : DelegatingHandler
//{
//    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
//    {
//        // Execute the request
//        var response = await base.SendAsync(request, cancellationToken);

//        if (response.Content != null)
//        {
//            // Read the raw JSON
//            var content = await response.Content.ReadAsStringAsync();

//            // Fix the specific date format issue by stripping " UTC"
//            // This turns "2023-01-01 12:00:00 UTC" into "2023-01-01 12:00:00"
//            var fixedContent = content.Replace(" UTC\"", "\"");

//            // Replace the response content with the fixed version
//            response.Content = new StringContent(fixedContent, System.Text.Encoding.UTF8, "application/json");
//        }

//        return response;
//    }
//}

public class TmdbService
{
    public static string ApiKey => Environment.GetEnvironmentVariable("TMDB_API_KEY") ?? "967abbed236b6e3d97da4ced26b2199c";

    private readonly HttpClient _httpClient;
    private readonly OClient _oClient;
    private readonly TMDbClient _tClient;
    private readonly ISettingsService _settingsService;
    private readonly Func<TSMovie, bool> filterNoise;
    private readonly CacheRepo _cacheRepo;

    public TmdbService(
        OClient oClient,
        TMDbClient tClient,
        IHttpClientFactory httpClientFactory,
        CacheRepo cacheRepo,
        ISettingsService settingsService)
    {
        _oClient = oClient ?? throw new ArgumentNullException(nameof(oClient));
        _tClient = tClient ?? throw new ArgumentNullException(nameof(tClient));
        _httpClient = httpClientFactory?.CreateClient("tmdb") ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _cacheRepo = cacheRepo;
        _settingsService = settingsService;

        filterNoise = x => x.GenreIds?.Count > 0 && x is { PosterPath: not null, ReleaseDate: not null };
    }

    // -------------------------------------------------------------------------
    // Properties — populated by Init()
    // -------------------------------------------------------------------------
    public List<WatchableVisualMedia> TrendingMovies { get; private set; } = new();
    public List<WatchableVisualMedia> NowPlayingMovies { get; private set; } = new();
    public List<WatchableVisualMedia> UpcomingMovies { get; private set; } = new();
    public List<WatchableVisualMedia> TopRatedMovies { get; private set; } = new();
    public List<WatchableVisualMedia> PopularMovies { get; private set; } = new();
    public List<WatchableVisualMedia> PopularPeople { get; private set; } = new();
    public List<WatchableVisualMedia> TvShowsOnTheAir { get; private set; } = new();
    public List<WatchableVisualMedia> TvShowsAiringToday { get; private set; } = new();  // FIX: was always a copy of TvShowsOnTheAir
    public List<WatchableVisualMedia> NetflixOriginals { get; private set; } = new();
    public List<WatchableVisualMedia> AmazonOriginals { get; private set; } = new();
    public List<WatchableVisualMedia> PopularTvShows { get; private set; } = new();
    public List<WatchableVisualMedia> TopRatedTvShows { get; private set; } = new();
    public List<WatchableVisualMedia> Genres { get; private set; } = new();
    public List<WatchableVisualMedia> NowPlayingMoviesTrailers { get; private set; } = new();
    public List<WatchableVisualMedia> UpcomingMoviesTrailers { get; private set; } = new();

    // -------------------------------------------------------------------------
    // Init — double-checked, force-refresh safe, two-phase loading
    // -------------------------------------------------------------------------
    private Task? _initTask;
    private bool _isInitialized;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private TaskCompletionSource _phase1Tcs = new();

    /// <summary>
    /// Awaiting this means only Trending + Genres are ready — enough to show
    /// the first section of the main page immediately.
    /// </summary>
    public Task Phase1Complete => _phase1Tcs.Task;

    public void ResetInitialization()
    {
        _isInitialized = false;
        _initTask = null;
        _phase1Tcs = new TaskCompletionSource();
    }

    public async Task Init(bool forceRefresh = false)
    {
        if (_isInitialized && !forceRefresh)
            return;

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_isInitialized && !forceRefresh)
                return;

            if (forceRefresh)
            {
                _isInitialized = false;
                _initTask = null;
                _phase1Tcs = new TaskCompletionSource();
                await _cacheRepo.ClearHomePageCachesAsync().ConfigureAwait(false);
            }

            if (_initTask == null)
                _initTask = InternalInitAsync();

            await _initTask.ConfigureAwait(false);
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task InternalInitAsync()
    {
        async Task<List<WatchableVisualMedia>> Safe(Func<Task<List<WatchableVisualMedia>>> f)
        {
            try { return await f().ConfigureAwait(false) ?? new(); }
            catch { return new(); }
        }

        await _settingsService.Initialization.ConfigureAwait(false);

        // ── Phase 1 — Trending + Genres only, fires first ─────────────
        // These two are enough to render the first visible sections.
        var trendingTask = Safe(() => GetTrendingAsync());
        var nowPlayingTask = Safe(() => GetNowPlayingMoviesAsync());
        

        await Task.WhenAll(trendingTask, nowPlayingTask).ConfigureAwait(false);

        TrendingMovies = await trendingTask;
        NowPlayingMovies = await nowPlayingTask;

        // Signal ViewModel that Phase 1 is ready — it can start rendering
        _phase1Tcs.TrySetResult();

        // ── Phase 2 — remaining sources in parallel ────────────────────
        
        var upcomingTask = Safe(() => GetUpcomingMoviesAsync());
        var genresTask = Safe(() => GetMovieGenresAsync());

        var netflixTask = Safe(() => GetNetflixOriginalsAsync());
        var primeTask = Safe(() => GetAmazonOriginalsAsync());

        var topRatedTask = Safe(() => GetTopRatedMoviesAsync());
        var topRatedTvTask = Safe(() => GetTvShowsTopRatedAsync());

        var popularTvTask = Safe(() => GetTvShowsPopularAsync());

        var popularMoviesTask = Safe(() => GetPopularMoviesAsync());
        var popularPeopleTask = Safe(() => GetPopularPeopleAsync());

        await Task.WhenAll(
            genresTask, upcomingTask, topRatedTask, popularMoviesTask,
            popularPeopleTask, netflixTask, primeTask,
            popularTvTask, topRatedTvTask
        ).ConfigureAwait(false);

        Genres = await genresTask;
        UpcomingMovies = await upcomingTask;
        TopRatedMovies = await topRatedTask;
        PopularMovies = await popularMoviesTask;
        PopularPeople = await popularPeopleTask;
        NetflixOriginals = await netflixTask;
        AmazonOriginals = await primeTask;
        PopularTvShows = await popularTvTask;
        TopRatedTvShows = await topRatedTvTask;

        _isInitialized = true;
    }

    // -------------------------------------------------------------------------
    // Trailers
    // -------------------------------------------------------------------------
    public async Task InitTrailers()
    {
        var nowPlayingTask = GetNowPlayingTrailersAsync();
        var upcomingTask = GetUpcomingTrailersAsync();

        await Task.WhenAll(nowPlayingTask, upcomingTask).ConfigureAwait(false);

        NowPlayingMoviesTrailers = await nowPlayingTask;
        UpcomingMoviesTrailers = await upcomingTask;
    }

    public async Task<List<WatchableVisualMedia>> GetNowPlayingTrailersAsync(int page = 1)
    {
        var movies = await GetNowPlayingMoviesAsync(page).ConfigureAwait(false);
        return await FetchTrailersForMoviesAsync(movies).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetUpcomingTrailersAsync(int page = 1)
    {
        var movies = await GetUpcomingMoviesAsync(page).ConfigureAwait(false);
        return await FetchTrailersForMoviesAsync(movies).ConfigureAwait(false);
    }

    // FIX: Replaced serial foreach (N sequential API calls) with parallel Task.WhenAll.
    // Before: 10 movies × ~200ms each = ~2 seconds of sequential waiting.
    // After:  all 10 fire at once, total time ≈ the slowest single call (~200ms).
    private async Task<List<WatchableVisualMedia>> FetchTrailersForMoviesAsync(List<WatchableVisualMedia> movies)
    {
        var detailTasks = movies.Select(m => GetMovieAsync(m.Id)).ToList();
        var details = await Task.WhenAll(detailTasks).ConfigureAwait(false);

        var trailers = new List<WatchableVisualMedia>();
        foreach (var movieDetails in details)
        {
            if (movieDetails?.Videos?.Results == null || !movieDetails.Videos.Results.Any())
                continue;

            var t = Transformer.Instance.ToMediaList(movieDetails.Videos.Results).FirstOrDefault();
            if (t != null)
                trailers.Add(t);
        }
        //foreach (var movie in movies)
        //{
        //    var movieDetails = await GetMovieAsync(movie.Id);
        //    if (movieDetails?.Videos?.Results != null && movieDetails.Videos.Results.Any())
        //    {
        //        var t = Transformer.Instance.ToMediaList(movieDetails.Videos.Results).FirstOrDefault();
        //        if (t != null) trailers.Add(t);
        //    }
        //}
        return trailers;
    }

    // -------------------------------------------------------------------------
    // Movie lists
    // -------------------------------------------------------------------------
    public async Task<List<WatchableVisualMedia>> GetTrendingAsync(int page = 1)
    {
        try
        {
            var data = await _cacheRepo.Default.GetOrCreateAsync($"trendingAll-{page}", async () =>
            {
                var movies = await _tClient.GetTrendingAllAsync(TimeWindow.Day, page).ConfigureAwait(false);
                return Transformer.Instance.ToMediaList(movies.Results).ToList();
            }).ConfigureAwait(false);

            return data.Shuffle().Take(8).OrderByDescending(x => x.TmdbRating).ToList();
        }
        catch (Exception ex)
        {
            try { SentryHelper.SendException(ex); } catch { }
            return new();
        }
    }

    public async Task<List<WatchableVisualMedia>> GetNowPlayingMoviesAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"now_playing-{_settingsService.RegionCode}-all-{page}"
            : $"now_playing-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            SearchContainer<TSMovie> result;
            if (_settingsService.LangCode == null)
            {
                result = await _tClient.GetMovieNowPlayingListAsync(region: _settingsService.RegionCode, page: page).ConfigureAwait(false);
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
                result = await movies.Query(page).ConfigureAwait(false);
            }

            if (result?.Results == null) return new();
            return result.Results.Where(filterNoise).ToMediaList(true);
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetUpcomingMoviesAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"upcoming-{_settingsService.RegionCode}-all-{page}"
            : $"upcoming-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            SearchContainer<TSMovie> result;
            if (_settingsService.LangCode == null)
            {
                result = await _tClient.GetMovieUpcomingListAsync(region: _settingsService.RegionCode, page: page).ConfigureAwait(false);
            }
            else
            {
                var movies = _tClient.DiscoverMoviesAsync();
                movies.WhereOriginalLanguageIs(_settingsService.LangCode);
                movies.WhereReleaseDateIsInRegion(_settingsService.RegionCode);
                var today = DateTime.UtcNow;
                movies.WherePrimaryReleaseDateIsAfter(today.AddDays(6));
                movies.OrderBy(DiscoverMovieSortBy.PrimaryReleaseDate);
                result = await movies.Query(page).ConfigureAwait(false);
            }

            if (result?.Results == null) return new();
            return result.Results.Where(filterNoise).ToMediaList(true);
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetPopularMoviesAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"popularMovies-{page}", async () =>
        {
            var items = await _tClient.GetMoviePopularListAsync(page: page).ConfigureAwait(false);
            if (items == null) return new();
            return items.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetTopRatedMoviesAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"topRatedMovies-{page}", async () =>
        {
            var items = await _tClient.GetMovieTopRatedListAsync(page: page).ConfigureAwait(false);
            if (items == null) return new();
            return items.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetMovieGenresAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync("movieGenres", async () =>
        {
            var genres = await _tClient.GetMovieGenresAsync().ConfigureAwait(false);
            return genres.Select(x => new WatchableVisualMedia
            {
                Id = x.Id,
                Name = x.Name,
                MediaType = MediaType.Genre
            }).ToList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetTvGenresAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync("tvGenres", async () =>
        {
            var genres = await _tClient.GetTvGenresAsync().ConfigureAwait(false);
            return genres.Select(x => new WatchableVisualMedia
            {
                Id = x.Id,
                Name = x.Name,
                MediaType = MediaType.Genre
            }).ToList();
        }).ConfigureAwait(false);
    }

    // -------------------------------------------------------------------------
    // Discover
    // -------------------------------------------------------------------------
    public async Task<List<WatchableVisualMedia>> DiscoverMoviesAsync(int genreId, int startYear = 0, int endYear = 0, string lang = null, int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"discoverMovies-{genreId}-{startYear}-{endYear}-{lang}-{page}", async () =>
        {
            var movies = _tClient.DiscoverMoviesAsync();
            if (startYear != 0) movies.WherePrimaryReleaseDateIsAfter(new DateTime(startYear, 1, 1));
            if (endYear != 0) movies.WherePrimaryReleaseDateIsBefore(new DateTime(endYear, 12, 31));
            movies.IncludeWithAnyOfGenre(new List<int> { genreId });
            if (lang != null) movies.WhereOriginalLanguageIs(lang);
            movies.OrderBy(DiscoverMovieSortBy.PopularityDesc);

            var items = await movies.Query(page).ConfigureAwait(false);
            if (items?.Results == null) return new();
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> DiscoverTvShowsAsync(int startYear, int endYear, int genreId, string lang, int page = 1)
    {
        var tvs = _tClient.DiscoverTvShowsAsync();
        tvs.WhereFirstAirDateIsAfter(new DateTime(startYear, 1, 1));
        tvs.WhereFirstAirDateIsBefore(new DateTime(endYear, 12, 31));
        tvs.WhereGenresInclude(new List<int> { genreId });
        tvs.WhereOriginalLanguageIs(lang);
        tvs.OrderBy(DiscoverTvShowSortBy.PopularityDesc);

        var items = await tvs.Query(page).ConfigureAwait(false);
        if (items?.Results == null) return new();
        return items.Results.ToMediaList();
    }

    // -------------------------------------------------------------------------
    // People
    // -------------------------------------------------------------------------
    public async Task<List<WatchableVisualMedia>> GetPopularPeopleAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"popularPeople-{page}", async () =>
        {
            var items = await _tClient.GetPersonPopularListAsync(page).ConfigureAwait(false);
            if (items == null) return new();
            return items.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<Person> GetPersonAsync(int personId)
    {
        return await _cacheRepo.PersonDetails.GetOrCreateAsync($"{personId}_personSummary", async () =>
            await _tClient.GetPersonAsync(personId,
                PersonMethods.Images | PersonMethods.MovieCredits | PersonMethods.TvCredits
            ).ConfigureAwait(false)
        ).ConfigureAwait(false);
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetCastImages(int personId)
    {
        return await _cacheRepo.CastImages.GetOrCreateAsync($"{personId}_personImages", async () =>
        {
            var images = await _tClient.GetPersonImagesAsync(personId).ConfigureAwait(false);
            if (images?.Profiles == null) return new List<WatchableVisualMedia>();
            return images.Profiles.ToMediaList();
        }).ConfigureAwait(false);
    }

    // -------------------------------------------------------------------------
    // Movie details
    // -------------------------------------------------------------------------
    public async Task<Movie> GetMovieAsync(int movieId)
    {
        return await _cacheRepo.MovieSummary.GetOrCreateAsync($"{movieId}_movieSummary", async () =>
        {
            try
            {
                return await _tClient.GetMovieAsync(movieId,
                            MovieMethods.Credits
                            | MovieMethods.Images
                            | MovieMethods.Similar
                            | MovieMethods.Videos
                            | MovieMethods.Recommendations
                            | MovieMethods.ExternalIds
                            | MovieMethods.WatchProviders
                        ).ConfigureAwait(false);
            }
            catch (JsonReaderException)
            {
                return await _tClient.GetMovieAsync(movieId,
                                            MovieMethods.Credits
                                            | MovieMethods.Images
                                            | MovieMethods.Similar
                                            | MovieMethods.Recommendations
                                            | MovieMethods.ExternalIds
                                            | MovieMethods.WatchProviders
                                        ).ConfigureAwait(false);
            }
            
        }).ConfigureAwait(false);
    }

    public async Task<SearchContainer<SearchBase>> SearchMovies(string query, int page = 1)
    {
        return await _tClient.SearchMultiAsync(query, page).ConfigureAwait(false);
    }

    // -------------------------------------------------------------------------
    // TV details
    // -------------------------------------------------------------------------
    public async Task<TvSeason> GetSeason(int showId, int seasonNumber)
    {
        return await _cacheRepo.TvSeasonSummary.GetOrCreateAsync($"{showId}_tvSeasonSummary_{seasonNumber}", async () =>
        {
            try
            {
                return await _tClient.GetTvSeasonAsync(showId, seasonNumber,
                            TvSeasonMethods.Credits | TvSeasonMethods.Images | TvSeasonMethods.Videos
                        ).ConfigureAwait(false);
            }
            catch (JsonReaderException)
            {
                return await _tClient.GetTvSeasonAsync(showId, seasonNumber,
                            TvSeasonMethods.Credits | TvSeasonMethods.Images
                        ).ConfigureAwait(false);
            }
        }).ConfigureAwait(false);
    }

    public async Task<TvShow> GetTvShow(int mediaId)
    {
        return await _cacheRepo.TvShowSummary.GetOrCreateAsync($"{mediaId}_tvSeasonSummary", async () =>
        {
            TvShow tv;
            try
            {
                tv = await _tClient.GetTvShowAsync(mediaId,
                TvShowMethods.Credits
                | TvShowMethods.Recommendations
                | TvShowMethods.Similar
                | TvShowMethods.Videos
                | TvShowMethods.WatchProviders
                | TvShowMethods.ExternalIds
                ).ConfigureAwait(false);
            }
            catch (JsonReaderException)
            {
                tv = await _tClient.GetTvShowAsync(mediaId,
                TvShowMethods.Credits
                | TvShowMethods.Recommendations
                | TvShowMethods.Similar
                | TvShowMethods.WatchProviders
                | TvShowMethods.ExternalIds
                ).ConfigureAwait(false);
            }            

            tv.PosterPath = MediaMapper.Img(ImageType.Poster, tv.PosterPath);
            tv.BackdropPath = MediaMapper.Backdrop(tv.BackdropPath, highRes: true);
            return tv;
        }).ConfigureAwait(false);
    }

    // -------------------------------------------------------------------------
    // TV show lists
    // -------------------------------------------------------------------------
    public async Task<List<WatchableVisualMedia>> GetTvShowsOnTheAirAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_on_air-{_settingsService.RegionCode}-all-{page}"
            : $"tv_on_air-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            var tvs = _tClient.DiscoverTvShowsAsync();
            tvs.WhereAirDateIsAfter(DateTime.Now.Subtract(TimeSpan.FromHours(1)));
            tvs.WhereAirDateIsBefore(DateTime.Now.AddHours(1));
            tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
            tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
            var items = await tvs.Query(page).ConfigureAwait(false);
            if (items == null) return new();
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetTvShowsAiringTodayAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_airing_today-{_settingsService.RegionCode}-all-{page}"
            : $"tv_airing_today-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            var tvs = _tClient.DiscoverTvShowsAsync();
            tvs.WhereAirDateIsAfter(DateTime.Now);
            tvs.WhereAirDateIsBefore(DateTime.Now.AddDays(1));
            tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
            tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
            var items = await tvs.Query(page).ConfigureAwait(false);
            if (items?.Results == null) return new();
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetNetflixOriginalsAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"netflix_originals-{_settingsService.RegionCode}-all-{page}"
            : $"netflix_originals-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            var tvs = _tClient.DiscoverTvShowsAsync();
            tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
            tvs.WhereNetworksInclude(new List<int> { 213 });
            tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
            var items = await tvs.Query(page).ConfigureAwait(false);
            if (items == null) return new();
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetAmazonOriginalsAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"prime_videos-{_settingsService.RegionCode}-all-{page}"
            : $"prime_videos-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            var tvs = _tClient.DiscoverTvShowsAsync();
            tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
            tvs.WhereNetworksInclude(new List<int> { 1024 });
            tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
            var items = await tvs.Query(page).ConfigureAwait(false);
            if (items == null) return new();
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetTvShowsPopularAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_popular-{_settingsService.RegionCode}-all-{page}"
            : $"tv_popular-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            var tvs = _tClient.DiscoverTvShowsAsync();
            tvs.WhereOriginalLanguageIs(_settingsService.LangCode);
            tvs.OrderBy(DiscoverTvShowSortBy.PopularityDesc);
            var items = await tvs.Query(page).ConfigureAwait(false);
            if (items?.Results == null) return new();
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetTvShowsTopRatedAsync(int page = 1)
    {
        var key = _settingsService.LangCode == null
            ? $"tv_top_rated-{_settingsService.RegionCode}-all-{page}"
            : $"tv_top_rated-{_settingsService.RegionCode}-{_settingsService.LangCode}-{page}";

        return await _cacheRepo.Default.GetOrCreateAsync(key, async () =>
        {
            var data = await _tClient.GetTvShowListAsync(TvShowListType.TopRated, page).ConfigureAwait(false);
            if (data == null) return new();
            return data.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    // -------------------------------------------------------------------------
    // Trailers (raw)
    // -------------------------------------------------------------------------
    public async Task<IEnumerable<WatchableVisualMedia>> GetTrailersAsync(int id)
    {
        return await _cacheRepo.MovieVideos.GetOrCreateAsync($"{id}_movieTrailers", async () =>
        {
            var videosWrapper = await _httpClient.GetFromJsonAsync<VideosWrapper>(
                $"{TmdbUrls.Trailers(id)}&api_key={ApiKey}"
            ).ConfigureAwait(false);

            if (videosWrapper?.results == null || videosWrapper.results.Length == 0)
                return new List<WatchableVisualMedia>();

            return videosWrapper.results
                .Where(v => v.site?.Equals("YouTube", StringComparison.OrdinalIgnoreCase) == true
                         && (v.type?.Equals("Teaser", StringComparison.OrdinalIgnoreCase) == true
                          || v.type?.Equals("Trailer", StringComparison.OrdinalIgnoreCase) == true))
                .Select(x => new WatchableVisualMedia
                {
                    ExtraInfo = x.name,
                    Name = x.key,
                    MediaType = MediaType.Video,
                    Image = x.Thumbnail
                })
                .ToList();
        }).ConfigureAwait(false);
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetSeriesTrailersAsync(int id)
    {
        return await _cacheRepo.SeriesVideos.GetOrCreateAsync($"{id}_seriesTrailers", async () =>
        {
            var videosWrapper = await _httpClient.GetFromJsonAsync<VideosWrapper>(
                $"{TmdbUrls.SeriesTrailers(id)}&api_key={ApiKey}"
            ).ConfigureAwait(false);

            if (videosWrapper?.results == null || videosWrapper.results.Length == 0)
                return new List<WatchableVisualMedia>();

            return videosWrapper.results
                .Where(v => v.site?.Equals("YouTube", StringComparison.OrdinalIgnoreCase) == true
                         && (v.type?.Equals("Teaser", StringComparison.OrdinalIgnoreCase) == true
                          || v.type?.Equals("Trailer", StringComparison.OrdinalIgnoreCase) == true))
                .Select(x => new WatchableVisualMedia
                {
                    ExtraInfo = x.name,
                    Name = x.key,
                    MediaType = MediaType.Video,
                    Image = x.Thumbnail
                })
                .ToList();
        }).ConfigureAwait(false);
    }

    // -------------------------------------------------------------------------
    // Watch providers & IMDB rating
    // -------------------------------------------------------------------------
    public async Task<string> GetImdbRating(string imdbId)
    {
        if (string.IsNullOrWhiteSpace(imdbId)) return "";
        return await _cacheRepo.MediaImdbRating.GetOrCreateAsync($"{imdbId}_imdbRating", async () =>
        {
            // Offload blocking call to background thread
            var item = await Task.Run(() => _oClient.GetItem(imdbId));
            if (item != null && item.Ratings.Count > 0)
                return item.Ratings[0].Value.Replace("/10", "");
            return "";
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchProvider1>> GetWatchProvidersAsync(int mediaId, bool isTvShow = false)
    {
        var region = _settingsService.RegionCode ?? "IN";

        try
        {
            SingleResultContainer<Dictionary<string, WatchProviders>> watchProviders;

            if (isTvShow)
            {
                var tv = await GetTvShow(mediaId).ConfigureAwait(false);
                watchProviders = tv?.WatchProviders;
            }
            else
            {
                var movie = await GetMovieAsync(mediaId).ConfigureAwait(false);
                watchProviders = movie?.WatchProviders;
            }

            if (watchProviders?.Results == null) return new();
            if (!watchProviders.Results.TryGetValue(region, out var regionData)) return new();

            var all = new List<WatchProviderItem>();
            if (regionData.FlatRate != null) all.AddRange(regionData.FlatRate);
            if (regionData.Rent != null) all.AddRange(regionData.Rent);
            if (regionData.Buy != null) all.AddRange(regionData.Buy);

            return all
                .DistinctBy(p => p.ProviderId)
                .OrderBy(p => p.DisplayPriority ?? int.MaxValue)
                .Select(p => new WatchProvider1
                {
                    ProviderId = p.ProviderId ?? 0,
                    ProviderName = p.ProviderName,
                    LogoPath = p.LogoPath,
                    LogoUrl = $"https://image.tmdb.org/t/p/w92{p.LogoPath}" // set explicitly
                })
                .ToList();
        }
        catch (Exception ex)
        {
            try { SentryHelper.SendException(ex); } catch { }
            return new();
        }
    }

    public async Task<string> GetDeepLinkUrl(int mediaId, string provider, MediaType type)
    {
        string bridgeLink;
        if(type == MediaType.Movie)
        {
            bridgeLink = $"https://www.themoviedb.org/movie/{mediaId}/watch?locale={_settingsService.RegionCode}";
        }
        else
        {
            bridgeLink = $"https://www.themoviedb.org/tv/{mediaId}/watch?locale={_settingsService.RegionCode}";
        }
        var htmlContent = await _httpClient.GetStringAsync(bridgeLink);
        var deepLink = ExtractDeepLink(htmlContent, provider);
        return deepLink;
    }

    public string ExtractDeepLink(string html, string providerKeyword)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;

        // Pattern looks for 'href="...", 'src="..."', or 'url(...)' containing your keyword
        // It handles both double and single quotes
        string pattern = $@"href=[""']([^""']*(?:{Regex.Escape(providerKeyword)})[^""']*)[""']";

        var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);

        return match.Success ? match.Groups[1].Value : null;
    }
}