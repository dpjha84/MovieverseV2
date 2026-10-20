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

public partial class HistoryPageModel : BasePageModel
{
    // The item currently shown in the 3-dot bottom sheet
    [ObservableProperty] private WatchableVisualMedia _selectedItem;
    [ObservableProperty] private bool _isQuickActionsVisible = false;
    EnrichmentService _enrichmentService;

    public HistoryPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, ISettingsService settingsService,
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
        WeakReferenceMessenger.Default.Register<HistoryChangedMessage>(this, (r, m) =>
        {
            _dataLoaded = false; // Mark for reload on next Appearing
        });
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
    {
        { "MoviesPage", MovieHistory },
        { "SeriesPage", TvShowHistory },
		//{ "SeasonsPage", SeasonWatchlist },
		{ "EpisodesPage", EpisodeHistory },
		//{ nameof(Videos), Videos }
	};
    }
    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        TemplateCommands.Register(pageKey: null, showQuickActions: null);
        WeakReferenceMessenger.Default.Unregister<HistoryChangedMessage>(this);
    }
    public override void NavigatedTo()
    {
        base.NavigatedTo();
        TemplateCommands.Register(
            pageKey: nameof(HistoryPageModel),
            showQuickActions: new RelayCommand<WatchableVisualMedia>(item =>
            {
                if (item == null) return;
                SelectedItem = item;
                IsQuickActionsVisible = true;
            })
        );
    }
    [ObservableProperty] private bool _isRefreshing;

    public ObservableRangeCollection<WatchableVisualMedia> MovieHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TvShowHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SeasonHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> EpisodeHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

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

    protected override void ResetLists()
    {
        base.ResetLists();
        MovieHistory.Clear();
        TvShowHistory.Clear();
        SeasonHistory.Clear();
        EpisodeHistory.Clear();
        FavoritePeople.Clear();
    }

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        await _storageService.Init();
        ResetLists();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "Movies",
            Container = MovieHistory,
            Page = "MoviesPage",
            Items = _storageService.GetHistorylist().ToList()
        });
        mediaLists.Add(new MediaList
        {
            Title = "TV Shows",
            Container = TvShowHistory,
            Page = "SeriesPage",
            Items = _storageService.GetHistorylist(MediaType.Tv).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //	Title = "Seasons",
        //	Container = SeasonHistory,
        //	Items = storageService.GetHistorylist(MediaType.Season).ToList()
        //});
        mediaLists.Add(new MediaList
        {
            Title = "Episodes",
            Container = EpisodeHistory,
            Page = "EpisodesPage",
            Items = _storageService.GetHistorylist(MediaType.Episode).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //    Title = "Seasons",
        //    Container = FavoritePeople,
        //    Items = storageService.GetFavoritePersonList().ToList()
        //});
        //mediaLists.Add(new MediaList
        //{
        // Title = "Episodes",
        // Container = FavoritePeople,
        // Items = storageService.GetFavoritePersonList().ToList()
        //});
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }
}