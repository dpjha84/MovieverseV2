using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class MoviesViewModel : BasePageModel
{
    [ObservableProperty] private bool _isEmpty = false;
    [ObservableProperty] private string _emptyMessage = "";

    public MoviesViewModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { PageType.NowPlayingMoviesPage.ToString(),      NowPlayingMovies     },
            { PageType.UpcomingMoviesPage.ToString(),        UpcomingMovies       },
            { PageType.PopularMoviesPage.ToString(),         PopularMovies        },
            { PageType.TopRatedMoviesPage.ToString(),        TopRatedMovies       },
            { PageType.PopularPersonsPage.ToString(),        PopularPersons       },
            { PageType.NetflixOriginalsPage.ToString(),      NetflixOriginals     },
            { PageType.AmazonPrimeOriginalsPage.ToString(),  AmazonPrimeOriginals },
            { PageType.Trending.ToString(),                  Trending             },
            { PageType.Popular.ToString(),                   Popular              },
            { PageType.TopRated.ToString(),                  TopRated             },
        };
    }

    // ── Collections ───────────────────────────────────────────────────────
    public ObservableRangeCollection<WatchableVisualMedia> NowPlayingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TrendingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> UpcomingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PopularMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TopRatedMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PopularPersons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> NetflixOriginals { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> AmazonPrimeOriginals { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Trending { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Popular { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TopRated { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> DiscoverItems { get; } = new();

    // ── Incremental loading state ──────────────────────────────────────────
    private List<MediaList> _allMediaLists = new();
    private int _loadedSectionCount = 0;
    private const int SectionsPerBatch = 3;

    // ── ResetLists ────────────────────────────────────────────────────────
    protected override void ResetLists()
    {
        base.ResetLists();
        _loadedSectionCount = 0;
        _allMediaLists.Clear();
        TrendingMovies.Clear();
        NowPlayingMovies.Clear();
        UpcomingMovies.Clear();
        PopularMovies.Clear();
        TopRatedMovies.Clear();
        PopularPersons.Clear();
        NetflixOriginals.Clear();
        AmazonPrimeOriginals.Clear();
        Popular.Clear();
        TopRated.Clear();
        DiscoverItems.Clear();
    }

    // ── LoadData ──────────────────────────────────────────────────────────
    protected override async Task LoadData(bool isForceRefresh = false)
    {
        var reg = _settingsService.Region;
        var lang = _settingsService.Language;

        ResetLists();

        // Start full init in background — don't await yet
        var initTask = _tmdbService.Init(isForceRefresh);

        // Await only Phase 1 (Trending + NowPlaying) — renders first 2 sections fast.
        // Phase1Complete is guaranteed to resolve within 10s due to per-request timeout,
        // and always resolves even if InternalInitAsync throws.
        await _tmdbService.Phase1Complete;
        await Task.Delay(2000);
        // FIX: If Phase 1 came back empty (total network failure / timeout),
        // show empty state and let user pull-to-refresh rather than showing
        // a blank page with no feedback.
        if (!_tmdbService.TrendingMovies.Any() && !_tmdbService.NowPlayingMovies.Any())
        {
            IsEmpty = true;
            EmptyMessage = _connectivity.NetworkAccess != NetworkAccess.Internet
                ? "No internet connection.\nPlease check your network and pull to refresh."
                : "Could not load content.\nPlease pull to refresh.";
            return;
        }

        // Clear empty state when data loads
        IsEmpty = false;

        // Build full section list — Phase 1 items populated, Phase 2 items null for now
        _allMediaLists = new List<MediaList>
        {
            // ── Phase 1 — available immediately ──────────────────────────────
            new() { Title = "Trending movies",    Page = nameof(PageType.TrendingMoviesPage),    Container = TrendingMovies,   Items = _tmdbService.TrendingMovies   },
            new() { Title = "Now playing movies", Page = nameof(PageType.NowPlayingMoviesPage),  Container = NowPlayingMovies, Items = _tmdbService.NowPlayingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },

            // ── Phase 2 — items populated after initTask completes ───────────
            new() { Title = "Upcoming movies",    Page = nameof(PageType.UpcomingMoviesPage),       Container = UpcomingMovies,       Items = null, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },
            new() { Title = "Discover by Genre",                                                     Container = DiscoverItems,        Items = null },
            new() { Title = "Netflix originals",  Page = nameof(PageType.NetflixOriginalsPage),      Container = NetflixOriginals,     Items = null, ExtraInfo1 = lang },
            new() { Title = "Prime Originals",    Page = nameof(PageType.AmazonPrimeOriginalsPage),  Container = AmazonPrimeOriginals, Items = null, ExtraInfo1 = lang },
            new() { Title = "Top rated movies",   Page = nameof(PageType.TopRatedMoviesPage),        Container = TopRatedMovies,       Items = null },
            new() { Title = "Top rated TV shows", Page = nameof(PageType.TopRated),                  Container = TopRated,             Items = null },
            new() { Title = "Popular people",     Page = nameof(PageType.PopularPersonsPage),        Container = PopularPersons,       Items = null },
            new() { Title = "Popular movies",     Page = nameof(PageType.PopularMoviesPage),         Container = PopularMovies,        Items = null },
            new() { Title = "Popular TV shows",   Page = nameof(PageType.Popular),                   Container = Popular,              Items = null, ExtraInfo1 = lang },
        };

        // Render Phase 1 sections immediately on main thread
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            MovieListsToDisplay.Add(_allMediaLists[0]);
            _allMediaLists[0].Container.AddRange(_allMediaLists[0].Items);

            MovieListsToDisplay.Add(_allMediaLists[1]);
            _allMediaLists[1].Container.AddRange(_allMediaLists[1].Items);

            _loadedSectionCount = 2;
        });

        // Wait for full init to complete
        await initTask;

        // Populate Phase 2 items now that all data is available
        _allMediaLists[2].Items = _tmdbService.UpcomingMovies;
        _allMediaLists[3].Items = _tmdbService.Genres;
        _allMediaLists[4].Items = _tmdbService.NetflixOriginals;
        _allMediaLists[5].Items = _tmdbService.AmazonOriginals;
        _allMediaLists[6].Items = _tmdbService.TopRatedMovies;
        _allMediaLists[7].Items = _tmdbService.TopRatedTvShows;
        _allMediaLists[8].Items = _tmdbService.PopularPeople;
        _allMediaLists[9].Items = _tmdbService.PopularMovies;
        _allMediaLists[10].Items = _tmdbService.PopularTvShows;

        // Load remaining sections in batches — 3 at a time with 32ms breathing room
        // so the UI has time to render each batch before the next arrives.
        var remaining = _allMediaLists.Skip(_loadedSectionCount).ToList();

        foreach (var batch in remaining.Chunk(SectionsPerBatch))
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                foreach (var section in batch)
                {
                    MovieListsToDisplay.Add(section);
                    if (section.Items?.Any() == true)
                        section.Container.AddRange(section.Items);
                }
            });

            _loadedSectionCount += batch.Length;

            // ~2 frames at 60fps — gives UI time to render each batch
            await Task.Delay(32);
        }

        // Fire prefetch as background work — never await this.
        // Warms the cache for the most likely-to-be-tapped items so
        // detail page navigation is instant on first tap.
        _ = Task.Run(async () =>
        {
            await Task.Delay(1500); // wait for UI to fully settle first
            await _tmdbService.PrefetchAsync(
                _tmdbService.TrendingMovies.Take(5)
                .Concat(_tmdbService.NowPlayingMovies.Take(3))
                .Concat(_tmdbService.PopularMovies.Take(3)));
        });
    }

    // ── Commands ──────────────────────────────────────────────────────────

    // LoadMore is a no-op — batching in LoadData handles everything automatically
    [RelayCommand]
    private Task LoadMore() => Task.CompletedTask;

    [RelayCommand]
    private async Task Search()
    {
        await Shell.Current.GoToAsync(nameof(SearchPage));
    }
}