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

public partial class WatchlistPageModel : BasePageModel
{
    // The item currently shown in the 3-dot bottom sheet
    [ObservableProperty] private WatchableVisualMedia _selectedItem;
    [ObservableProperty] private bool _isQuickActionsVisible = false;
    EnrichmentService _enrichmentService;

    public WatchlistPageModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService,
        EnrichmentService enrichmentService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        _enrichmentService = enrichmentService;
        //TemplateCommands.ShowQuickActionsCommand = new RelayCommand<WatchableVisualMedia>(item =>
        //{
        //    //Debug.WriteLine($"ShowQuickActionsCommand hit: {item?.Name}");
        //    if (item == null) return;
        //    SelectedItem = item;
        //    IsQuickActionsVisible = true;
        //});
        WeakReferenceMessenger.Default.Register<WatchlistChangedMessage>(this, (r, m) =>
        {
            // Reset the flag so Appearing() will trigger a reload
            _dataLoaded = false;
            if(_isNavigatedTo)
                MainThread.BeginInvokeOnMainThread(async () => await LoadData());
        });

        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { "MoviesPage", MovieWatchlist },
            { "SeriesPage", TvShowWatchlist },
            { "SeasonsPage", SeasonWatchlist },
            { "EpisodesPage", EpisodeWatchlist },
			//{ nameof(Videos), Videos }
		};
    }

    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        TemplateCommands.Register(pageKey: null, showQuickActions: null);
        WeakReferenceMessenger.Default.Unregister<WatchlistChangedMessage>(this);
    }
    public override void NavigatedTo()
    {
        base.NavigatedTo();
        TemplateCommands.Register(
            pageKey: nameof(WatchlistPageModel),
            showQuickActions: new RelayCommand<WatchableVisualMedia>(item =>
            {
                if (item == null) return;
                SelectedItem = item;
                IsQuickActionsVisible = true;
            })
        );
    }

    [ObservableProperty] private bool _isRefreshing;

    public ObservableRangeCollection<WatchableVisualMedia> MovieWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TvShowWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SeasonWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> EpisodeWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

    private IDisposable _listenerRegistration;
    public const string WatchlistMovie = "watchlist-movie";

    //public void StartListening()
    //{
    //    var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;
    //    if (string.IsNullOrEmpty(uid)) return;

    //    // 1. Point to the nested collection
    //    var query = CrossFirebaseFirestore.Current
    //        .GetCollection("users")
    //        .GetDocument(uid)
    //        .GetCollection(WatchlistMovie);

    //    // 2. Start the real-time snapshot listener
    //    _listenerRegistration = query.AddSnapshotListener<WatchableVisualMedia>((snapshot) =>
    //    {
    //        if (snapshot == null || snapshot.Documents == null) return;

    //        // 'doc' here is the IDocumentSnapshot<WatchableVisualMedia>
    //        var items = snapshot.Documents
    //            .Select(doc => doc.Data) // In some versions of Plugin.Firebase, .Data is used
    //            .ToList();

    //        // ALTERNATIVELY, if .Data doesn't work, use:
    //        // var items = snapshot.Documents.Select(doc => doc.ToObject<WatchableVisualMedia>()).ToList();

    //        MainThread.BeginInvokeOnMainThread(() =>
    //        {
    //            MovieWatchlist.Clear();
    //            foreach (var item in items)
    //            {
    //                MovieWatchlist.Add(item);
    //            }
    //        });
    //    });
    //}

    //// Always stop the listener when the ViewModel/Page is destroyed
    //public void Dispose()
    //{
    //    _listenerRegistration?.Dispose();
    //}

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

    protected override void ResetLists()
    {
        base.ResetLists();
        MovieWatchlist.Clear();
        TvShowWatchlist.Clear();
        SeasonWatchlist.Clear();
        EpisodeWatchlist.Clear();
        FavoritePeople.Clear();
    }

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

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        await _storageService.Init();
        ResetLists();
        //await _storageService.Init();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "Movies",
            Container = MovieWatchlist,
            Page = "MoviesPage",
            Items = _storageService.GetWatchlist().ToList()
        });
        mediaLists.Add(new MediaList
        {
            Title = "TV Shows",
            Container = TvShowWatchlist,
            Page = "SeriesPage",
            Items = _storageService.GetWatchlist(MediaType.Tv).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //	Title = "Seasons",
        //	Container = SeasonWatchlist,
        //	Page = "SeasonsPage",
        //	Items = _storageService.GetWatchlist(MediaType.Season).ToList()
        //});
        mediaLists.Add(new MediaList
        {
            Title = "Episodes",
            Container = EpisodeWatchlist,
            Page = "EpisodesPage",
            Items = _storageService.GetWatchlist(MediaType.Episode).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //    Title = "Favorite People",
        //    Container = FavoritePeople,
        //    Items = _storageService.GetFavoritePersonList().ToList()
        //});
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }
}
