using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Helpers;
using Movieverse.Messages;
using Movieverse.Models;
using System.Diagnostics;

namespace Movieverse.PageModels;

public partial class MoviesViewModel : BasePageModel
{
    private readonly EnrichmentService _enrichmentService;
    private readonly HashSet<string> _renderedHomeSections = new(StringComparer.Ordinal);
    private bool _hasRenderedPhaseOne;

    [ObservableProperty] private bool _isEmpty = false;
    [ObservableProperty] private string _emptyMessage = "";

    // The item currently shown in the 3-dot bottom sheet
    [ObservableProperty] private WatchableVisualMedia _selectedItem;
    [ObservableProperty] private bool _isQuickActionsVisible = false;

    public MoviesViewModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService,
        EnrichmentService enrichmentService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        _enrichmentService = enrichmentService;
        _tmdbService.HomeFeedSectionLoaded += OnHomeFeedSectionLoaded;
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
    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        TemplateCommands.Register(pageKey: null, showQuickActions: null);
    }
    public override void NavigatedTo()
    {
        base.NavigatedTo();
        TemplateCommands.Register(
            pageKey: nameof(MoviesViewModel),
            showQuickActions: new RelayCommand<WatchableVisualMedia>(item =>
            {
                if (item == null) return;
                SelectedItem = item;
                IsQuickActionsVisible = true;
            }),
            watchOn: new AsyncRelayCommand<WatchableVisualMedia>(async item =>
            {
                if (item == null || item.TopProviderId == 0) return;
                await WatchProviderLauncher.LaunchAsync(_tmdbService, item.TopProviderId, item.Id, item.Name, item.MediaType);
            })
        );
    }

    // ── Collections ───────────────────────────────────────────────────────────
    public ObservableRangeCollection<WatchableVisualMedia> NowPlayingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TrendingMovies { get; } = new();
    //public ObservableRangeCollection<WatchableVisualMedia> WatchableNow { get; } = new(); // NEW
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

    // ── Section list state ────────────────────────────────────────────────────
    private List<MediaList> _allMediaLists = new();

    // ── ResetLists ────────────────────────────────────────────────────────────
    protected override void ResetLists()
    {
        base.ResetLists();
        _hasRenderedPhaseOne = false;
        _renderedHomeSections.Clear();
        TrendingMovies.Clear();
        //WatchableNow.Clear();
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

    // ── LoadData ──────────────────────────────────────────────────────────────
    protected override async Task LoadData(bool isForceRefresh = false)
    {
        var reg = _settingsService.Region;
        var lang = _settingsService.Language;

        ResetLists();
        IsEmpty = false;

        _allMediaLists = new List<MediaList>
        {
            new() { Title = "Trending movies", Page = nameof(PageType.TrendingMoviesPage), Container = TrendingMovies },
            new() { Title = "Now playing movies", Page = nameof(PageType.NowPlayingMoviesPage), Container = NowPlayingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },
            new() { Title = "Upcoming movies", Page = nameof(PageType.UpcomingMoviesPage), Container = UpcomingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },
            new() { Title = "Discover by Genre", Container = DiscoverItems },
            new() { Title = "Netflix originals", Page = nameof(PageType.NetflixOriginalsPage), Container = NetflixOriginals, ExtraInfo1 = lang },
            new() { Title = "Prime Originals", Page = nameof(PageType.AmazonPrimeOriginalsPage), Container = AmazonPrimeOriginals, ExtraInfo1 = lang },
            new() { Title = "Top rated movies", Page = nameof(PageType.TopRatedMoviesPage), Container = TopRatedMovies },
            new() { Title = "Top rated TV shows", Page = nameof(PageType.TopRated), Container = TopRated },
            new() { Title = "Popular people", Page = nameof(PageType.PopularPersonsPage), Container = PopularPersons },
            new() { Title = "Popular movies", Page = nameof(PageType.PopularMoviesPage), Container = PopularMovies },
            new() { Title = "Popular TV shows", Page = nameof(PageType.Popular), Container = Popular, ExtraInfo1 = lang }
        };
        _hasRenderedPhaseOne = true;

        // Start full TMDB init — fire and forget, we await Phase1 separately
        var initTask = _tmdbService.Init(isForceRefresh);

        // Also ensure StorageService is ready so we can stamp watchlist state
        // This is fast (in-memory after first Init) and runs in parallel with TMDB
        var storageTask = _storageService.Init();

        // Wait max 5 seconds for Phase 1 (Trending + NowPlaying)
        // After 5s we proceed with whatever loaded — could be empty on bad network
        await Task.WhenAny(_tmdbService.Phase1Complete, Task.Delay(TimeSpan.FromSeconds(5)));

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            AddHomeFeedSection("Trending movies", _tmdbService.TrendingMovies.Take(10).ToList());
            AddHomeFeedSection("Now playing movies", _tmdbService.NowPlayingMovies.Take(10).ToList());
        });

        foreach (var section in _tmdbService.GetCompletedHomeFeedSections())
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
                AddHomeFeedSection(section.Key, section.Value));
        }

        // ── Wait for TMDB data; storage can finish while sections render ────
        await initTask;

        // ── Total failure check ───────────────────────────────────────────────
        if (!_tmdbService.TrendingMovies.Any()
            && !_tmdbService.NowPlayingMovies.Any()
            && !_tmdbService.PopularMovies.Any())
        {
            await storageTask;
            IsEmpty = true;
            EmptyMessage = _connectivity.NetworkAccess != NetworkAccess.Internet
                ? "No internet connection.\nPlease check your network and pull to refresh."
                : "Could not load content.\nPlease pull to refresh.";
            return;
        }

        // ── Update Phase 1 containers if they were empty when rendered ────────
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (!TrendingMovies.Any() && _tmdbService.TrendingMovies.Any())
                TrendingMovies.AddRange(_tmdbService.TrendingMovies);
            if (!NowPlayingMovies.Any() && _tmdbService.NowPlayingMovies.Any())
                NowPlayingMovies.AddRange(_tmdbService.NowPlayingMovies);
        });

        // ── Stamp enrichment + watchlist state on Phase 1 items ──────────────
        // StampFromCacheAsync reads persisted provider data from disk cache —
        // on second launch this makes provider badges appear instantly with no API calls.
        // StampWatchlistState uses in-memory HashSet — O(1) per item, no I/O.
        await _enrichmentService.StampFromCacheAsync(TrendingMovies);
        await _enrichmentService.StampFromCacheAsync(NowPlayingMovies);

        // Stamp enrichment + watchlist state on Phase 2 items
        await _enrichmentService.StampFromCacheAsync(_tmdbService.PopularMovies);
        await _enrichmentService.StampFromCacheAsync(_tmdbService.TopRatedMovies);

        await storageTask;
        _enrichmentService.StampWatchlistState(TrendingMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(NowPlayingMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(_tmdbService.PopularMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(_tmdbService.TopRatedMovies, MediaType.Movie);

        const int itemsToPrefetch = 10;
        _ = Task.Run(async () =>
        {
            // Small delay so the UI fully settles before background work starts
            await Task.Delay(1500);

            // Enqueue top items for provider enrichment
            var itemsToEnrich = _tmdbService.TrendingMovies.Take(itemsToPrefetch)
                .Concat(_tmdbService.NowPlayingMovies.Take(itemsToPrefetch))
                .Concat(_tmdbService.PopularMovies.Take(itemsToPrefetch))
                .ToList();

            _enrichmentService.Enqueue(itemsToEnrich);

            // Prefetch the visible trending items without warming every home-feed section.
            await _tmdbService.PrefetchAsync(
                _tmdbService.TrendingMovies.Take(itemsToPrefetch));
        });
    }

    private void OnHomeFeedSectionLoaded(string title, List<WatchableVisualMedia> items)
    {
        MainThread.BeginInvokeOnMainThread(() => AddHomeFeedSection(title, items));
    }

    private void AddHomeFeedSection(string title, List<WatchableVisualMedia> items)
    {
        if (!_hasRenderedPhaseOne)
            return;

        var sectionIndex = _allMediaLists.FindIndex(section => section.Title == title);
        if (sectionIndex < 0)
            return;

        var section = _allMediaLists[sectionIndex];
        var sectionItems = title == "Discover by Genre" ? items : items.Take(10).ToList();
        if (_renderedHomeSections.Contains(title))
        {
            if (section.Container.Count == 0 && sectionItems.Count > 0)
            {
                section.Items = sectionItems;
                section.Container.AddRange(sectionItems);
            }
            return;
        }

        _renderedHomeSections.Add(title);
        section.Items = sectionItems;
        if (sectionItems.Count > 0)
            section.Container.AddRange(sectionItems);

        var insertIndex = _allMediaLists
            .Take(sectionIndex)
            .Count(loadedSection => MovieListsToDisplay.Contains(loadedSection));
        MovieListsToDisplay.Insert(insertIndex, section);
    }

    // ── Quick Actions (3-dot menu) ────────────────────────────────────────────

    /// <summary>
    /// Shows the 3-dot bottom sheet for a movie card.
    /// Bound to the ⋮ button on TrendingMoviesTemplate and MovieListTemplate.
    /// </summary>
    //[RelayCommand]
    //private void ShowQuickActions(WatchableVisualMedia item)
    //{
    //    if (item == null) return;
    //    SelectedItem = item;
    //    IsQuickActionsVisible = true;
    //}

    [RelayCommand]
    private void DismissQuickActions()
    {
        IsQuickActionsVisible = false;
        SelectedItem = null;
    }

    /// <summary>
    /// Toggles watchlist state for the selected item from the 3-dot menu.
    /// Updates in-memory state immediately so UI reflects change without reload.
    /// </summary>
    [RelayCommand]
    private async Task QuickToggleWatchlist()
    {
        if (SelectedItem == null) return;
        if (!await RequireWriteAccessAsync())
        {
            IsQuickActionsVisible = false;
            return;
        }

        var item = SelectedItem;
        var collection = item.MediaType == MediaType.Tv
            ? StorageService.WatchlistSeries
            : StorageService.WatchlistMovie;

        try
        {
            if (item.IsOnWatchlist)
            {
                await _storageService.RemoveFromStorage(collection, item);
                _enrichmentService.UpdateWatchlistState(item, isOnWatchlist: false);
                ShowSnackbar($"'{item.Name}' removed from watchlist");
            }
            else
            {
                await _storageService.AddToStorage(collection, item);
                _enrichmentService.UpdateWatchlistState(item, isOnWatchlist: true);
                ShowSnackbar($"'{item.Name}' added to watchlist");
            }

            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new WatchlistChangedMessage(item.MediaType));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"QuickToggleWatchlist error: {ex.Message}");
        }
        finally
        {
            IsQuickActionsVisible = false;
        }
    }

    /// <summary>
    /// Toggles history state for the selected item from the 3-dot menu.
    /// </summary>
    [RelayCommand]
    private async Task QuickToggleHistory()
    {
        if (SelectedItem == null) return;
        if (!await RequireWriteAccessAsync())
        {
            IsQuickActionsVisible = false;
            return;
        }

        var item = SelectedItem;
        var collection = item.MediaType == MediaType.Tv
            ? StorageService.HistorySeries
            : StorageService.HistoryMovie;

        try
        {
            if (item.IsOnHistory)
            {
                await _storageService.RemoveFromStorage(collection, item);
                _enrichmentService.UpdateHistoryState(item, isOnHistory: false);
                ShowSnackbar($"'{item.Name}' removed from history", showHistory: true);
            }
            else
            {
                await _storageService.AddToStorage(collection, item);
                _enrichmentService.UpdateHistoryState(item, isOnHistory: true);
                ShowSnackbar($"'{item.Name}' added to history", showHistory: true);
            }

            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new HistoryChangedMessage(item.MediaType));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"QuickToggleHistory error: {ex.Message}");
        }
        finally
        {
            IsQuickActionsVisible = false;
        }
    }

    /// <summary>
    /// Launches the streaming app for a watchable item directly from the main page.
    /// Bound to the Watch On button on TrendingMoviesTemplate and WatchableNowTemplate.
    /// </summary>
    [RelayCommand]
    private async Task WatchOn(WatchableVisualMedia item)
    {
        if (item == null || item.TopProviderId == 0) return;
        await WatchProviderLauncher.LaunchAsync(_tmdbService, item.TopProviderId, item.Id, item.Name, item.MediaType);
    }

    // ── Other commands ────────────────────────────────────────────────────────

    [RelayCommand]
    private Task LoadMore() => Task.CompletedTask;

    [RelayCommand]
    private async Task Search()
    {
        await Shell.Current.GoToAsync(nameof(SearchPage));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ShowSnackbar(string message, bool showHistory = false)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var snackbar = Snackbar.Make(
                message,
                actionButtonText: "VIEW",
                action: () =>
                {
                    if (Application.Current.MainPage is AppShell shell)
                    {
                        if (showHistory)
                            shell.OpenHistory();
                        else
                            shell.OpenWatchlist();
                    }
                },
                duration: TimeSpan.FromSeconds(3),
                visualOptions: new SnackbarOptions { CornerRadius = new CornerRadius(10) });

            await snackbar.Show();
        });
    }
}