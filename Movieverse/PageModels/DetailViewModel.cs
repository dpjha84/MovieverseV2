using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Helpers;
using Movieverse.Messages;
using Movieverse.Models;
using TMDbLib.Objects.General;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

public abstract partial class DetailViewModel : BasePageModel
{
    private readonly IInAppReviewService _reviewService;

    [ObservableProperty] string _historyIconSource = "history";
    [ObservableProperty] string _watchlistIconSource = "bookmark";
    [ObservableProperty] private string _releaseDate;
    [ObservableProperty] private string _releaseYear;
    [ObservableProperty] private string _backdrop;
    [ObservableProperty] private string _image;
    [ObservableProperty] private string _imdbRating;
    //[ObservableProperty] private int _watchProvidersCount;
    //protected ObservableRangeCollection<WatchProvider> WatchProviders { get; } = new();

    protected DetailViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService, IInAppReviewService reviewService, ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        _reviewService = reviewService;
    }

    protected abstract WatchableVisualMedia CreateWatchableMedia();

    protected string GetWatchlistCollection(MediaType mediaType) => mediaType switch
    {
        MediaType.Movie => StorageService.WatchlistMovie,
        MediaType.Tv => StorageService.WatchlistSeries,
        MediaType.Season => StorageService.WatchlistSeason,
        MediaType.Episode => StorageService.WatchlistEpisode,
        _ => throw new ArgumentOutOfRangeException(nameof(mediaType), $"Unsupported watchlist type: {mediaType}")
    };

    protected string GetHistoryCollection(MediaType mediaType) => mediaType switch
    {
        MediaType.Movie => StorageService.HistoryMovie,
        MediaType.Tv => StorageService.HistorySeries,
        MediaType.Season => StorageService.HistorySeason,
        MediaType.Episode => StorageService.HistoryEpisode,
        _ => throw new ArgumentOutOfRangeException(nameof(mediaType), $"Unsupported history type: {mediaType}")
    };

    [RelayCommand]
    protected virtual async Task AddToWatchlist()
    {
        if (!await RequireWriteAccessAsync())
            return;

        try
        {
            var media = CreateWatchableMedia();
            var collection = GetWatchlistCollection(media.MediaType);

            bool exists = await _storageService.InCollection(collection, media.Id);

            if (!exists)
            {
                await _storageService.AddToStorage(collection, media);
                WatchlistIconSource = "bookmark_filled";
                ShowSnackBar($"'{media.Name}' added to watchlist");
                await InAppReviewHelper.OnPositiveUserActionAsync(_reviewService);
            }
            else
            {
                await _storageService.RemoveFromStorage(collection, media);
                WatchlistIconSource = "bookmark";
                ShowSnackBar($"'{media.Name}' removed from watchlist");
            }

            //await _settingsService.Initialization;
            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new WatchlistChangedMessage(media.MediaType));
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", "Could not update watchlist", "OK");
        }
    }

    [RelayCommand]
    protected virtual async Task AddToHistory()
    {
        if (!await RequireWriteAccessAsync())
            return;

        try
        {
            var media = CreateWatchableMedia();
            var collection = GetHistoryCollection(media.MediaType);

            bool exists = await _storageService.InCollection(collection, media.Id);

            if (!exists)
            {
                await _storageService.AddToStorage(collection, media);
                HistoryIconSource = "history_filled";
                ShowSnackBar($"'{media.Name}' added to history", showHistory: true);

                // User just marked something as watched — ideal moment to ask for review.
                // InAppReviewHelper handles throttling so this won't show every time.
                await InAppReviewHelper.OnPositiveUserActionAsync(_reviewService);
            }
            else
            {
                await _storageService.RemoveFromStorage(collection, media);
                HistoryIconSource = "history";
                ShowSnackBar($"'{media.Name}' removed from history", showHistory: true);
            }

            //await _settingsService.Initialization;
            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new HistoryChangedMessage(media.MediaType));
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Error", "Could not update history", "OK");
        }
    }

    [RelayCommand]
    protected async Task ManageCustomLists()
    {
        if (!await RequireWriteAccessAsync())
            return;

        try
        {
            var media = CreateWatchableMedia();
            var lists = await _storageService.GetCustomMediaLists();
            const string createListOption = "+ Create a list";
            var listOptions = new Dictionary<string, (CustomMediaList List, bool ContainsMedia)>();

            foreach (var list in lists)
            {
                var isInList = await _storageService.IsInCustomMediaList(list.Id, media.Id);
                var action = isInList ? "Remove from" : "Add to";
                listOptions[$"{action} {list.Name}"] = (list, isInList);
            }

            var options = new[] { createListOption }.Concat(listOptions.Keys).ToArray();
            var selected = await Shell.Current.DisplayActionSheetAsync("My Lists", "Cancel", null, options);

            if (selected == createListOption)
            {
                var name = await Shell.Current.DisplayPromptAsync(
                    "Create a list",
                    "Give your list a name",
                    "Create",
                    "Cancel",
                    "e.g. Weekend watchlist",
                    maxLength: 40);

                if (string.IsNullOrWhiteSpace(name))
                    return;

                var createdList = await _storageService.CreateCustomMediaList(name);
                await _storageService.AddToCustomMediaList(createdList.Id, media);
                await Toast.Make($"Created “{createdList.Name}” and added {media.Name}").Show();
                _settingsService.LastDataChangedTime = DateTime.Now;
                return;
            }

            if (selected == "Cancel" || selected is null ||
                !listOptions.TryGetValue(selected, out var selectedList))
                return;

            if (selectedList.ContainsMedia)
            {
                await _storageService.RemoveFromCustomMediaList(selectedList.List.Id, media.Id);
                await Toast.Make($"Removed from “{selectedList.List.Name}”").Show();
            }
            else
            {
                await _storageService.AddToCustomMediaList(selectedList.List.Id, media);
                await Toast.Make($"Added to “{selectedList.List.Name}”").Show();
            }

            _settingsService.LastDataChangedTime = DateTime.Now;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
        {
            await Shell.Current.DisplayAlertAsync("List already exists", "Choose another name for your list.", "OK");
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not update your list.", "OK");
        }
    }

    protected void ShowSnackBar(string message, bool showHistory = false)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var snackbarOptions = new SnackbarOptions
            {
                CornerRadius = new CornerRadius(10),
                BackgroundColor = Color.FromArgb("#3A3A3F"),
                TextColor = Colors.White,
                ActionButtonTextColor = Color.FromArgb("#00C8F8")
            };

            var snackBar = Snackbar.Make(
                message,
                actionButtonText: "VIEW",
                action: () =>
                {
                    if (App.Current.MainPage is AppShell shell)
                    {
                        if (showHistory)
                            shell.OpenHistory();
                        else
                            shell.OpenWatchlist();
                    }
                },
                duration: TimeSpan.FromSeconds(3),
                visualOptions: snackbarOptions);

            await snackBar.Show();
        });
    }

    [RelayCommand]
    protected async Task OpenProvider(WatchProvider1 provider)
    {
        if (provider == null) return;
        IsBusy = true;
        try
        {
            var media = CreateWatchableMedia();
            await WatchProviderLauncher.LaunchAsync(_tmdbService, provider.ProviderId, media.Id, media?.Name, media.MediaType);
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected async Task LoadImdbRatingAsync(string imdbId)
    {
        try
        {
            var rating = await _tmdbService.GetImdbRating(imdbId).ConfigureAwait(false);
            MainThread.BeginInvokeOnMainThread(() => ImdbRating = rating);
        }
        catch { }
    }

    protected async Task LoadProvidersAndWatchStatusAsync(
    int mediaId,
    MediaType mediaType,
    bool isTvShow,
    string imdbId = null)
    {
        var watchlistTask = _storageService.InCollection(
            GetWatchlistCollection(mediaType), mediaId);
        var historyTask = _storageService.InCollection(
            GetHistoryCollection(mediaType), mediaId);
        var providersTask = _tmdbService.GetWatchProvidersAsync(mediaId, isTvShow);

        await Task.WhenAll(watchlistTask, historyTask, providersTask);

        WatchlistIconSource = watchlistTask.Result ? "bookmark_filled" : "bookmark";
        HistoryIconSource = historyTask.Result ? "history_filled" : "history";

        var providers = providersTask.Result
            .Where(p => WatchProviderLauncher.IsSupported(p.ProviderId))
            .ToList();

        //if (providers.Count > 0)
        //{
        //    WatchProviders.ReplaceRange(providers);
        //    WatchProvidersCount = providers.Count;
        //}

        if (!string.IsNullOrWhiteSpace(imdbId))
            _ = LoadImdbRatingAsync(imdbId);
    }
}