using Movieverse.Caching;
using Movieverse.Models;
using System.Collections.Concurrent;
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

public class TmdbService
{
    public static string ApiKey => Environment.GetEnvironmentVariable("TMDB_API_KEY") ?? "967abbed236b6e3d97da4ced26b2199c";

    private readonly HttpClient _httpClient;
    private readonly OClient _oClient;
    private readonly TMDbClient _tClient;
    private readonly ISettingsService _settingsService;
    private readonly Func<TSMovie, bool> filterNoise;
    private readonly CacheRepo _cacheRepo;
    public TMDbClient Client => _tClient;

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
    public List<WatchableVisualMedia> TvShowsAiringToday { get; private set; } = new();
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
    private readonly ConcurrentDictionary<string, List<WatchableVisualMedia>> _completedHomeFeedSections = new();

    public event Action<string, List<WatchableVisualMedia>>? HomeFeedSectionLoaded;

    public IReadOnlyDictionary<string, List<WatchableVisualMedia>> GetCompletedHomeFeedSections() =>
        new Dictionary<string, List<WatchableVisualMedia>>(_completedHomeFeedSections);

    /// <summary>
    /// Awaiting this means Trending + NowPlaying are ready — enough to render
    /// the first two sections of the main page immediately.
    /// </summary>
    public Task Phase1Complete => _phase1Tcs.Task;

    public void ResetInitialization()
    {
        _isInitialized = false;
        _initTask = null;
        _phase1Tcs = new TaskCompletionSource();
        _completedHomeFeedSections.Clear();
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
                _completedHomeFeedSections.Clear();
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
        // FIX: 10-second per-request timeout — prevents slow network requests
        // from blocking the app indefinitely. Each request fails fast and returns
        // an empty list so other sections still load normally.
        async Task<List<WatchableVisualMedia>> Safe(Func<Task<List<WatchableVisualMedia>>> f)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                return await f().WaitAsync(cts.Token).ConfigureAwait(false) ?? new();
            }
            catch { return new(); }
        }

        try
        {
            await _settingsService.Initialization.ConfigureAwait(false);

            // ── Phase 1 — Trending + NowPlaying only ─────────────────────────
            // These are enough to render the first two visible sections.
            // ViewModel awaits Phase1Complete before proceeding to render.
            var trendingTask = PublishHomeFeedSectionAsync(
                "Trending movies",
                Safe(() => GetTrendingAsync()),
                items => TrendingMovies = items);
            var nowPlayingTask = PublishHomeFeedSectionAsync(
                "Now playing movies",
                Safe(() => GetNowPlayingMoviesAsync()),
                items => NowPlayingMovies = items);

            await Task.WhenAll(trendingTask, nowPlayingTask).ConfigureAwait(false);

            // Signal ViewModel — Phase 1 data is ready, render can start
            _phase1Tcs.TrySetResult();

            // ── Phase 2 — all remaining sources in parallel ───────────────────
            var upcomingTask = Safe(() => GetUpcomingMoviesAsync());
            var genresTask = Safe(() => GetMovieGenresAsync());
            var netflixTask = Safe(() => GetNetflixOriginalsAsync());
            var primeTask = Safe(() => GetAmazonOriginalsAsync());
            var topRatedTask = Safe(() => GetTopRatedMoviesAsync());
            var topRatedTvTask = Safe(() => GetTvShowsTopRatedAsync());
            var popularTvTask = Safe(() => GetTvShowsPopularAsync());
            var popularMoviesTask = Safe(() => GetPopularMoviesAsync());
            var popularPeopleTask = Safe(() => GetPopularPeopleAsync());

            var publishedSectionTasks = new[]
            {
                PublishHomeFeedSectionAsync("Upcoming movies", upcomingTask, items => UpcomingMovies = items),
                PublishHomeFeedSectionAsync("Discover by Genre", genresTask, items => Genres = items),
                PublishHomeFeedSectionAsync("Netflix originals", netflixTask, items => NetflixOriginals = items),
                PublishHomeFeedSectionAsync("Prime Originals", primeTask, items => AmazonOriginals = items),
                PublishHomeFeedSectionAsync("Top rated movies", topRatedTask, items => TopRatedMovies = items),
                PublishHomeFeedSectionAsync("Top rated TV shows", topRatedTvTask, items => TopRatedTvShows = items),
                PublishHomeFeedSectionAsync("Popular TV shows", popularTvTask, items => PopularTvShows = items),
                PublishHomeFeedSectionAsync("Popular movies", popularMoviesTask, items => PopularMovies = items),
                PublishHomeFeedSectionAsync("Popular people", popularPeopleTask, items => PopularPeople = items)
            };

            await Task.WhenAll(
                publishedSectionTasks
            ).ConfigureAwait(false);

            _isInitialized = true;
        }
        //catch (Exception ex)
        //{
        //    // FIX: Always signal Phase1Complete even on failure.
        //    // Without this, any unhandled exception before Phase 1 completes
        //    // causes MoviesViewModel to hang forever on Phase1Complete await.
        //    _phase1Tcs.TrySetResult();
        //    _isInitialized = true;
        //    //Debug.WriteLine($"TmdbService.InternalInitAsync failed: {ex.Message}");
        //}
        finally
        {
            _phase1Tcs.TrySetResult();
            _isInitialized = true;
        }
    }

    private async Task PublishHomeFeedSectionAsync(
        string title,
        Task<List<WatchableVisualMedia>> sectionTask,
        Action<List<WatchableVisualMedia>> assign)
    {
        var items = await sectionTask.ConfigureAwait(false);
        assign(items);
        _completedHomeFeedSections[title] = items;
        HomeFeedSectionLoaded?.Invoke(title, items);
    }

    // -------------------------------------------------------------------------
    // Prefetch — warms the cache for visible items so detail pages load instantly
    // -------------------------------------------------------------------------
    public async Task PrefetchAsync(IEnumerable<WatchableVisualMedia> items)
    {
        if (items == null) return;

        foreach (var item in items)
        {
            try
            {
                switch (item.MediaType)
                {
                    case MediaType.Movie:
                        await GetMovieAsync(item.Id).ConfigureAwait(false);
                        break;
                    case MediaType.Tv:
                        await GetTvShow(item.Id).ConfigureAwait(false);
                        break;
                    case MediaType.People:
                        await GetPersonAsync(item.Id).ConfigureAwait(false);
                        break;
                }
                // Small stagger between requests — prevents rate limiting
                await Task.Delay(200).ConfigureAwait(false);
            }
            catch
            {
                // Never let prefetch errors surface to the user
            }
        }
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
        return trailers;
    }

    public async Task<List<WatchableVisualMedia>> GetTrendingAsync(string lang = null, string region = null, int page = 1)
    {
        try
        {
            // 1. Calculate the start date for the last 3 months
            DateTime threeMonthsAgo = DateTime.UtcNow.AddMonths(-3);
            DateTime today = DateTime.UtcNow;
            lang ??= _settingsService.LangCode;

            // Generate a cache key that honors the parameters and the rolling 3-month date bracket
            string cacheKey = $"trendingAll-{lang}-{region}-{page}";

            return await _cacheRepo.Default.GetOrCreateAsync(cacheKey, async () =>
            {
                // --- SOURCE 1: Popular Movies (Last 3 Months, sorted by popularity) ---
                var movieQuery = _tClient.DiscoverMoviesAsync();
                movieQuery.WherePrimaryReleaseDateIsAfter(threeMonthsAgo);
                movieQuery.WherePrimaryReleaseDateIsBefore(today);
                if (!string.IsNullOrEmpty(lang)) movieQuery.WhereOriginalLanguageIs(lang);
                //if (!string.IsNullOrEmpty(region)) movieQuery.WhereRegionIs(region);
                movieQuery.OrderBy(DiscoverMovieSortBy.PopularityDesc);

                var movieItems = await movieQuery.Query(page).ConfigureAwait(false);
                var topMovies = movieItems?.Results?.Where(x => x.VoteAverage > 7 && x.Popularity > 10).ToMediaList().Take(4).Shuffle().ToList() ?? new List<WatchableVisualMedia>();

                // --- SOURCE 2: Popular TV Shows ---
                var tvQuery = _tClient.DiscoverTvShowsAsync();
                if (!string.IsNullOrEmpty(lang)) tvQuery.WhereOriginalLanguageIs(lang);
                tvQuery.OrderBy(DiscoverTvShowSortBy.PopularityDesc);

                var tvItems = await tvQuery.Query(page).ConfigureAwait(false);
                var topTv = tvItems?.Results?.Where(x => x.VoteAverage > 7 && x.Popularity > 10).ToMediaList().Take(4).Shuffle().ToList() ?? new List<WatchableVisualMedia>();

                // --- SOURCE 3: Trending Items (Reusing your logic pattern without the random shuffle) ---
                var trendingResponse = await _tClient.GetTrendingAllAsync(TimeWindow.Week, page).ConfigureAwait(false);
                var topTrending = Transformer.Instance.ToMediaList(trendingResponse?.Results)
                                    .Take(4)
                                    .ToList() ?? new List<WatchableVisualMedia>();

                // --- COMBINE RESULTS IN THE SPECIFIED ORDER ---
                var combinedResults = new List<WatchableVisualMedia>();
                combinedResults.AddRange(topTv);       // Top 4 from Popular TV
                combinedResults.AddRange(topMovies);   // Top 4 from Popular Movies
                combinedResults.AddRange(topTrending); // Top 4 from Trending

                return combinedResults
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .ToList();
            }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            try { SentryHelper.SendException(ex); } catch { }
            return new List<WatchableVisualMedia>();
        }
    }

    public async Task<List<WatchableVisualMedia>> GetCachedSearchSuggestionsAsync()
    {
        var suggestions = TrendingMovies
            .Concat(PopularTvShows)
            .DistinctBy(item => (item.MediaType, item.Id))
            .ToList();
        if (suggestions.Count > 0)
            return suggestions;

        var cacheKey = $"trendingAll-{_settingsService.LangCode}--1";
        return await _cacheRepo.Default.TryGetAsync(cacheKey).ConfigureAwait(false) ?? new();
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
                movies.WherePrimaryReleaseDateIsBefore(today.AddDays(2));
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
                movies.WherePrimaryReleaseDateIsAfter(today.AddDays(15));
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
            return items.Results.ToMediaList();
        }).ConfigureAwait(false);
    }

    public async Task<List<WatchableVisualMedia>> GetTopRatedMoviesAsync(int page = 1)
    {
        return await _cacheRepo.Default.GetOrCreateAsync($"topRatedMovies-{page}", async () =>
        {
            var items = await _tClient.GetMovieTopRatedListAsync(page: page).ConfigureAwait(false);
            if (items == null) return new();
            return items.Results.ToMediaList();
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
            return items.Results.ToMediaList();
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
                // TMDB API occasionally returns non-ISO dates in Videos —
                // retry without Videos so movie details still load correctly.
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

    public async Task<SearchContainer<SearchBase>> SearchMovies(
        string query,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        return await _tClient.SearchMultiAsync(query, page, cancellationToken: cancellationToken).ConfigureAwait(false);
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

            tv.PosterPath = MediaMapper.Img(tv.PosterPath);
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
                    LogoUrl = $"https://image.tmdb.org/t/p/w92{p.LogoPath}"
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
        string bridgeLink = type == MediaType.Movie
            ? $"https://www.themoviedb.org/movie/{mediaId}/watch?locale={_settingsService.RegionCode}"
            : $"https://www.themoviedb.org/tv/{mediaId}/watch?locale={_settingsService.RegionCode}";

        var htmlContent = await _httpClient.GetStringAsync(bridgeLink);
        return ExtractDeepLink(htmlContent, provider);
    }

    public string ExtractDeepLink(string html, string providerKeyword)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;

        string pattern = $@"href=[""']([^""']*(?:{Regex.Escape(providerKeyword)})[^""']*)[""']";
        var match = Regex.Match(html, pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        return match.Success ? match.Groups[1].Value : null;
    }
}