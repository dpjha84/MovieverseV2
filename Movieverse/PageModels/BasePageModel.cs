using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Helpers;
using Movieverse.Models;
using System.Diagnostics;

namespace Movieverse.PageModels;

public abstract partial class BasePageModel : ObservableObject
{
    protected readonly IConnectivity _connectivity;
    protected readonly OClient _oClient;
    protected readonly StorageService _storageService;
    protected readonly TmdbService _tmdbService;
    protected readonly ISettingsService _settingsService;
    //protected readonly EnrichmentService _enrichmentService;
    protected bool _dataLoaded; // Make sure this line exists here
    protected bool _isNavigatedTo;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private string _pageTitle = "list";
    [ObservableProperty] private string _viewType = "grid";
    [ObservableProperty] private string _backdrop; // This generates 'public string Backdrop'
    protected DateTime _lastLoadTime = DateTime.MinValue;

    // Replaced Dictionary with a safer lookup
    protected Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>> pageToDataMapping = new();
    public ObservableRangeCollection<MediaList> MovieListsToDisplay { get; } = new();

    protected BasePageModel(TmdbService tmdbService)
    {
        _tmdbService = tmdbService;
    }

    protected BasePageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService, ISettingsService settingsService)
    {
        _tmdbService = tmdbService;
        _connectivity = connectivity;
        _oClient = oClient;
        _storageService = storageService;
        _settingsService = settingsService;
        //_enrichmentService = enrichmentService;
    }

    public bool IsNotBusy => !IsBusy;

    protected async Task<bool> RequireWriteAccessAsync()
    {
        if (_storageService.CanWrite)
            return true;

        var shell = Shell.Current;
        if (shell?.CurrentPage == null)
            return false;

        var logIn = await MainThread.InvokeOnMainThreadAsync(() =>
            shell.CurrentPage.DisplayAlertAsync(
                "Save your picks?",
                "Log in to sync your watchlist, history, and favorites.",
                "Log in",
                "Not now"));

        if (logIn)
            await MainThread.InvokeOnMainThreadAsync(() => shell.GoToAsync(nameof(LoginPage), true));

        return false;
    }

    protected virtual void ResetLists()
    {
        MovieListsToDisplay.Clear();
    }

    [RelayCommand]
    public virtual async Task Appearing()
    {
        // Wait for the animation to finish
        await Task.Delay(300);

        // Guard: If the user navigated away during the delay, stop here.
        //if (!_isNavigatedTo) return;

        await _settingsService.Initialization;

        bool isDataStale = _settingsService.LastLoginTime > _lastLoadTime ||
                          _settingsService.LastDataChangedTime > _lastLoadTime;

        if (!_dataLoaded || isDataStale)
        {
            await ExecuteLoadAsync(isManualRefresh: false);
            _dataLoaded = true;
            _lastLoadTime = DateTime.Now; // Update the timestamp
        }
    }

    [RelayCommand]
    public virtual async Task Refresh()
    {
        await ExecuteLoadAsync(isManualRefresh: true);
    }

    private async Task ExecuteLoadAsync(bool isManualRefresh)
    {
        try
        {
            if (isManualRefresh)
                IsRefreshing = true;
            else
                IsBusy = true;

            await LoadData(isManualRefresh); // This calls the subclass implementation
        }
        finally
        {
            await Task.Yield();
            MainThread.BeginInvokeOnMainThread(() =>
            {
                IsRefreshing = false;
                IsBusy = false;
            });
        }
    }
    protected abstract Task LoadData(bool isForceRefresh = false);

    [RelayCommand]
    private async Task OpenDiscoverItem(WatchableVisualMedia item)
    {
        try
        {
            //if (item.Name == "Trailers")
            //{
            //    IsBusy = true;
            //    await Shell.Current.GoToAsync(nameof(TrailersPage));
            //    return;
            //}
            var data = await _tmdbService.DiscoverMoviesAsync(genreId: item.Id);
            // convert data to ObservableRangeCollection
            var container = new ObservableRangeCollection<WatchableVisualMedia>(data);
            await Shell.Current.GoToAsync(nameof(ItemsPage), true, new Dictionary<string, object> { { "Items", container } });
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public virtual void NavigatedTo()
    {
        _isNavigatedTo = true;
        Shell.SetTabBarIsVisible(Shell.Current, true);
    }

    [RelayCommand]
    public virtual void NavigatedFrom() => _isNavigatedTo = false;

    [RelayCommand]
    public async Task Back()
    {
        try
        {
            if (Shell.Current.Navigation.NavigationStack.Count > 1)
            {
                await Shell.Current.Navigation.PopAsync(true);
            }
            else
            {
                await Shell.Current.GoToAsync("..");
            }
        }
        catch (Exception ex)
        {
            // Ultimate fallback - force navigation to root
            System.Diagnostics.Debug.WriteLine($"Back navigation failed: {ex.Message}");
            //await Shell.Current.GoToAsync("//DetailsPage");
        }
    }

    [RelayCommand]
    private async Task Home()
    {
        await Shell.Current.Navigation.PopToRootAsync(true);
        if (App.Current.MainPage is AppShell shell)
            shell.SwitchtoTab(0);
    }

    [RelayCommand]
    private async Task GoToPage(string page)
    {
        if (IsBusy || string.IsNullOrWhiteSpace(page)) return;

        IsBusy = true;
        try
        {
            if (pageToDataMapping.TryGetValue(page, out var data))
            {
                var queryParams = new Dictionary<string, object> { { "Items", data } };
                await Shell.Current.GoToAsync(nameof(ItemsPage), true, queryParams);
            }
            else
            {
                await Shell.Current.GoToAsync(page, true);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    protected async Task GoToDetails(WatchableVisualMedia monkey)
    {
        if (IsBusy || monkey == null || monkey.Id == 0) return;

        IsBusy = true;
        try
        {
            Shell.SetTabBarIsVisible(Shell.Current, false);
            await Task.Yield();

            SentryHelper.Send(() => SentrySdk.CaptureMessage($"GoToDetails: {monkey.MediaType} : {monkey.Name}"));
            WeakReferenceMessenger.Default.Send(new NavigatingToDetailMessage());
            switch (monkey.MediaType)
            {
                case MediaType.Movie:
                    {
                        var media = await _tmdbService.GetMovieAsync(monkey.Id);
                        await Shell.Current.GoToAsync("movie-details", true, new Dictionary<string, object>
        {
            { nameof(Media), media }
        });
                        break;
                    }
                case MediaType.Tv:
                    {
                        //var media = await _tmdbService.GetSeriesSummary(monkey.Id);
                        var media = await _tmdbService.GetTvShow(monkey.Id);

                        await Shell.Current.GoToAsync("series-details", true, new Dictionary<string, object>
                    {
                        { nameof(Media), media }
                    });
                        break;
                    }
                case MediaType.Season:
                    {
                        //var media = await _tmdbService.GetSeriesSummary(monkey.Id);
                        var season = await _tmdbService.GetSeason(monkey.Id, monkey.SeasonNumber);

                        await Shell.Current.GoToAsync(nameof(SeasonDetailsPage), true, new Dictionary<string, object>
                    {
                        {
                         nameof(PageParams), new PageParams
                         {
                          Season = season,
                          SeriesId = monkey.Id,
                          SeriesName = monkey.Name,
                    SeriesBackdrop = monkey.Backdrop
                         }
                        }
        });
                        break;
                    }
                case MediaType.Episode:
                    {
                        //var media = await _tmdbService.GetSeriesSummary(monkey.Id);
                        var season = await _tmdbService.GetSeason(monkey.SeriesId, monkey.SeasonNumber);
                        //var ep = int.Parse(monkey.Name.Split(' ')[1]);

                        await Shell.Current.GoToAsync(nameof(EpisodeDetailsPage), true, new Dictionary<string, object>
                 {
                  { nameof(EpPageParams), new EpPageParams {SeriesId = monkey.SeriesId, SeriesName = monkey.SeriesName, SeasonPosterPath = season.PosterPath, Episode = season.Episodes?.FirstOrDefault(x => x.EpisodeNumber == monkey.EpisodeNumber)} }
                 });
                        break;
                    }
                case MediaType.People:
                    await Shell.Current.GoToAsync(nameof(CastDetailsPage), true, new Dictionary<string, object>
                    {
                        { "Person", await _tmdbService.GetPersonAsync(monkey.Id) }
                    });
                    break;
                default:
                    Console.WriteLine("Media type not known");
                    break;
            }
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not open the page", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShowVideoById(WatchableVisualMedia video)
    {
        try
        {
            if (IsBusy || video == null)
                return;

            await Shell.Current.GoToAsync(nameof(VideoPage), true, new Dictionary<string, object>
            {
                { "ImagePath", video.Name }
            });
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not open the video", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShowImage(WatchableVisualMedia media)
    {
        if (media?.Name != null || string.IsNullOrWhiteSpace(media?.Image))
            return;
        try
        {
            //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowImage: {media.Id} {media.Name}"));
            await Shell.Current.GoToAsync(nameof(FullScreenImagesPage), true, new Dictionary<string, object>
            {
                { "Media", Tuple.Create(media, media.Image, MediaType.People) }
            });
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not open the image", "OK");
        }
    }

    [RelayCommand]
    private async Task ShowMovieImage(WatchableVisualMedia media)
    {
        if (media?.Name != null || string.IsNullOrWhiteSpace(media?.Image))
            return;
        try
        {
            //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowImage: {media.Id} {media.Name}"));
            await Shell.Current.GoToAsync(nameof(FullScreenImagesPage), true, new Dictionary<string, object>
            {
                { "Media", Tuple.Create(media, media.Image, media.MediaType) }
            });
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not open the image", "OK");
        }
    }

    //[RelayCommand]
    //private async Task WatchOn(WatchableVisualMedia item)
    //{
    //    if (item == null || item.TopProviderId == 0) return;
    //    await WatchProviderLauncher.LaunchAsync(_tmdbService, item.TopProviderId, item.Id, item.Name, item.MediaType);
    //}

    //[RelayCommand]
    //private void ShowQuickActions(WatchableVisualMedia item)
    //{
    //    if (item == null) return;
    //    //SelectedItem = item;
    //    //IsQuickActionsVisible = true;
    //}

    // Helper to hide keyboard across platforms
    protected void HideKeyboard()
    {
#if ANDROID
        var context = Platform.CurrentActivity;
        var inputMethodManager = context?.GetSystemService(Android.Content.Context.InputMethodService) as Android.Views.InputMethods.InputMethodManager;
        var currentFocus = context?.CurrentFocus;
        if (inputMethodManager != null && currentFocus != null)
        {
            inputMethodManager.HideSoftInputFromWindow(currentFocus.WindowToken, 0);
        }
#endif
    }
}
