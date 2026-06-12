using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Helpers;
using Movieverse.Messages;
using Movieverse.Models;
using Movieverse.Services;
using System.Diagnostics;

namespace Movieverse.PageModels;

public partial class MoviesViewModel : BasePageModel
{
    private readonly EnrichmentService _enrichmentService;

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
        //WeakReferenceMessenger.Default
        //.Register<QuickActionsRequestedMessage>(this, (r, m) =>
        //{
        //    var vm = (MoviesViewModel)r;
        //    vm.SelectedItem = m.Item;
        //    vm.IsQuickActionsVisible = true;
        //});
        //TemplateCommands.ShowQuickActionsCommand = new RelayCommand<WatchableVisualMedia>(item =>
        //{
        //    Debug.WriteLine($"ShowQuickActionsCommand hit: {item?.Name}");
        //    if (item == null) return;
        //    SelectedItem = item;
        //    IsQuickActionsVisible = true;
        //});

        //TemplateCommands.WatchOnCommand = new AsyncRelayCommand<WatchableVisualMedia>(async item =>
        //{
        //    if (item == null || item.TopProviderId == 0) return;
        //    await WatchProviderLauncher.LaunchAsync(item.TopProviderId, item.Name);
        //});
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
    private int _loadedSectionCount = 0;
    private const int SectionsPerBatch = 3;

    // ── ResetLists ────────────────────────────────────────────────────────────
    protected override void ResetLists()
    {
        base.ResetLists();
        _loadedSectionCount = 0;
        _allMediaLists.Clear();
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

        // Start full TMDB init — fire and forget, we await Phase1 separately
        var initTask = _tmdbService.Init(isForceRefresh);

        // Also ensure StorageService is ready so we can stamp watchlist state
        // This is fast (in-memory after first Init) and runs in parallel with TMDB
        var storageTask = _storageService.Init();

        // Wait max 5 seconds for Phase 1 (Trending + NowPlaying)
        // After 5s we proceed with whatever loaded — could be empty on bad network
        await Task.WhenAny(_tmdbService.Phase1Complete, Task.Delay(TimeSpan.FromSeconds(5)));

        _allMediaLists = new List<MediaList>
        {
            // Phase 1 — available immediately
            new() { Title = "Trending movies",    Page = nameof(PageType.TrendingMoviesPage),   Container = TrendingMovies,    Items = _tmdbService.TrendingMovies   },

            // Watchable Now — populated after enrichment runs (Phase 3)
            // Starts with null Items so it renders as empty and gets skipped
            //new() { Title = "Watchable Now",                                                     Container = WatchableNow,      Items = null },

            new() { Title = "Now playing movies", Page = nameof(PageType.NowPlayingMoviesPage), Container = NowPlayingMovies,  Items = _tmdbService.NowPlayingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },

            // Phase 2 — populated after initTask completes
            new() { Title = "Upcoming movies",    Page = nameof(PageType.UpcomingMoviesPage),       Container = UpcomingMovies,       Items = null, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },
            new() { Title = "Discover by Genre",                                                     Container = DiscoverItems,        Items = null },
            new() { Title = "Netflix originals",  Page = nameof(PageType.NetflixOriginalsPage),      Container = NetflixOriginals,     Items = null, ExtraInfo1 = lang },
            new() { Title = "Prime Originals",    Page = nameof(PageType.AmazonPrimeOriginalsPage),  Container = AmazonPrimeOriginals, Items = null, ExtraInfo1 = lang },
            new() { Title = "Top rated movies",   Page = nameof(PageType.TopRatedMoviesPage),        Container = TopRatedMovies,       Items = null },
            new() { Title = "Top rated TV shows", Page = nameof(PageType.TopRated),                  Container = TopRated,             Items = null },
            new() { Title = "Popular people",     Page = nameof(PageType.PopularPersonsPage),        Container = PopularPersons,       Items = null },
            new() { Title = "Popular movies",     Page = nameof(PageType.PopularMoviesPage),          Container = PopularMovies,        Items = null },
            new() { Title = "Popular TV shows",   Page = nameof(PageType.Popular),                   Container = Popular,              Items = null, ExtraInfo1 = lang },
        };

        // ── Render Phase 1 immediately ────────────────────────────────────────
        // Trending renders now. Watchable Now is skipped (Items null).
        // Now Playing renders if Phase 1 completed in time.
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            // Trending (index 0)
            MovieListsToDisplay.Add(_allMediaLists[0]);
            if (_allMediaLists[0].Items?.Any() == true)
                _allMediaLists[0].Container.AddRange(_allMediaLists[0].Items);

            // Skip index 1 (Watchable Now) — populated later by enrichment

            // Now Playing (index 2)
            MovieListsToDisplay.Add(_allMediaLists[1]);
            if (_allMediaLists[1].Items?.Any() == true)
                _allMediaLists[1].Container.AddRange(_allMediaLists[1].Items);

            _loadedSectionCount = 2; // 0, 1 (skipped), 2 all accounted for
        });

        // ── Wait for full TMDB init and StorageService ────────────────────────
        await Task.WhenAll(initTask, storageTask);

        // ── Total failure check ───────────────────────────────────────────────
        if (!_tmdbService.TrendingMovies.Any()
            && !_tmdbService.NowPlayingMovies.Any()
            && !_tmdbService.PopularMovies.Any())
        {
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
        _enrichmentService.StampWatchlistState(TrendingMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(NowPlayingMovies, MediaType.Movie);

        // ── Populate and render Phase 2 sections in batches ──────────────────
        _allMediaLists[2].Items = _tmdbService.UpcomingMovies;
        _allMediaLists[3].Items = _tmdbService.Genres;
        _allMediaLists[4].Items = _tmdbService.NetflixOriginals;
        _allMediaLists[5].Items = _tmdbService.AmazonOriginals;
        _allMediaLists[6].Items = _tmdbService.TopRatedMovies;
        _allMediaLists[7].Items = _tmdbService.TopRatedTvShows;
        _allMediaLists[8].Items = _tmdbService.PopularPeople;
        _allMediaLists[9].Items = _tmdbService.PopularMovies;
        _allMediaLists[10].Items = _tmdbService.PopularTvShows;

        // Stamp enrichment + watchlist state on Phase 2 items
        await _enrichmentService.StampFromCacheAsync(_tmdbService.PopularMovies);
        await _enrichmentService.StampFromCacheAsync(_tmdbService.TopRatedMovies);
        _enrichmentService.StampWatchlistState(_tmdbService.PopularMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(_tmdbService.TopRatedMovies, MediaType.Movie);

        // Render Phase 2 sections in batches (skip index 0, 1, 2 — already rendered)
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
            await Task.Delay(32); // ~2 frames at 60fps
        }
        _ = Task.Run(async () =>
        {
            // Small delay so the UI fully settles before background work starts
            await Task.Delay(1500);

            // Enqueue top items for provider enrichment
            var itemsToEnrich = _tmdbService.TrendingMovies.Take(10)
                .Concat(_tmdbService.NowPlayingMovies.Take(8))
                .Concat(_tmdbService.PopularMovies.Take(5))
                .ToList();

            _enrichmentService.Enqueue(itemsToEnrich);

            // Also prefetch detail cache for top trending items
            await _tmdbService.PrefetchAsync(
                _tmdbService.TrendingMovies.Take(12)
                .Concat(_tmdbService.NowPlayingMovies.Take(10))
                .Concat(_tmdbService.UpcomingMovies.Take(10))
                .Concat(_tmdbService.TopRatedMovies.Take(10))
                .Concat(_tmdbService.TopRatedTvShows.Take(10))
                .Concat(_tmdbService.NetflixOriginals.Take(10))
                .Concat(_tmdbService.AmazonOriginals.Take(10))
                .Concat(_tmdbService.PopularPeople.Take(10))
                .Concat(_tmdbService.PopularMovies.Take(10))
                .Concat(_tmdbService.PopularTvShows.Take(10))
                );

            // Wait for enrichment to finish (max 30 seconds)
            // then build Watchable Now from enriched items
            //var timeout = Task.Delay(TimeSpan.FromSeconds(30));
            // Poll every 2 seconds to check if enriched items are available
            //while (!timeout.IsCompleted)
            //{
            //    await Task.Delay(2000);

            //    var watchable = itemsToEnrich
            //        .Where(x => x.IsWatchable)
            //        .Take(12)
            //        .ToList();

            //    if (watchable.Count >= 3) // Only show section if we have meaningful data
            //    {
            //        await MainThread.InvokeOnMainThreadAsync(() =>
            //        {
            //            // Update the Watchable Now collection
            //            WatchableNow.Clear();
            //            WatchableNow.AddRange(watchable);

            //            // Insert Watchable Now section into display list if not already there
            //            var watchableSection = _allMediaLists[1];
            //            if (!MovieListsToDisplay.Contains(watchableSection))
            //            {
            //                // Insert after Trending (index 1 in display list)
            //                var trendingIndex = MovieListsToDisplay.IndexOf(_allMediaLists[0]);
            //                if (trendingIndex >= 0 && trendingIndex + 1 <= MovieListsToDisplay.Count)
            //                    MovieListsToDisplay.Insert(trendingIndex + 1, watchableSection);
            //                else
            //                    MovieListsToDisplay.Add(watchableSection);
            //            }
            //        });
            //        break; // Got enough watchable items — stop polling
            //    }

            //    if (timeout.IsCompleted) break;
            //}
        });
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
                ShowSnackbar($"'{item.Name}' removed from history");
            }
            else
            {
                await _storageService.AddToStorage(collection, item);
                _enrichmentService.UpdateHistoryState(item, isOnHistory: true);
                ShowSnackbar($"'{item.Name}' added to history");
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

    private void ShowSnackbar(string message)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var snackbar = Snackbar.Make(
                message,
                actionButtonText: "VIEW",
                action: () => { (Application.Current.MainPage as AppShell)?.SwitchtoTab(2); },
                duration: TimeSpan.FromSeconds(3),
                visualOptions: new SnackbarOptions { CornerRadius = new CornerRadius(10) });

            await snackbar.Show();
        });
    }
}