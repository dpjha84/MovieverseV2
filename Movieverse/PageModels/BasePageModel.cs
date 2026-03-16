using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using System.Diagnostics;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.TvShows;

namespace Movieverse.PageModels;

public class PageParams
{
    public TvSeason Season { get; set; }
    public WatchableVisualMedia Series { get; set; }
    public TvSeasonEpisode Episode { get; set; }
    public int SeriesId { get; set; }
    public string SeriesName { get; set; }
    public string SeriesBackdrop { get; set; }
}
public class EpPageParams
{
    public int SeasonNumber { get; set; }
    public string SeasonPosterPath { get; set; }
    public int SeriesId { get; set; }
    public string SeriesName { get; set; }
    public TvSeasonEpisode Episode { get; set; }
}

public abstract partial class BasePageModel : ObservableObject
{
    protected readonly IConnectivity _connectivity;
    protected readonly OClient _oClient;
    protected readonly StorageService _storageService;
    protected readonly TmdbService _tmdbService;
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

    protected BasePageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService)
    {
        _tmdbService = tmdbService;
        _connectivity = connectivity;
        _oClient = oClient;
        _storageService = storageService;
    }

    public bool IsNotBusy => !IsBusy;

    protected virtual void ResetLists()
    {
        MovieListsToDisplay.Clear();
    }

    [RelayCommand]
    public virtual async Task Appearing()
    {
        await Task.Delay(300);

        bool isDataStale = Globals.LastLoginTime > _lastLoadTime ||
                          Globals.LastDataChangedTime > _lastLoadTime;

        if (!_dataLoaded || isDataStale)
        {
            await ExecuteLoadAsync(isManualRefresh: false);
            _dataLoaded = true;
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
            if (isManualRefresh) IsRefreshing = true;
            else IsBusy = true;

            await LoadData(); // This calls the subclass implementation
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
        }
    }
    protected abstract Task LoadData();

    [RelayCommand]
    private async Task OpenDiscoverItem(WatchableVisualMedia item)
    {
        try
        {

            if (item.Name == "Trailers")
            {
                IsBusy = true;
                await Shell.Current.GoToAsync(nameof(TrailersPage));
                return;
            }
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
    public virtual void NavigatedTo() => _isNavigatedTo = true;

    [RelayCommand]
    public virtual void NavigatedFrom() => _isNavigatedTo = false;

    [RelayCommand]
    private async Task Back() => await Shell.Current.GoToAsync("..", true);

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
            switch (monkey.MediaType)
            {
                case MediaType.Movie:
                    {
                        var media = await _tmdbService.GetMovieAsync(monkey.Id);
                        await Shell.Current.GoToAsync(nameof(DetailsPage), true, new Dictionary<string, object>
        {
            { nameof(Media), media }
        });
                        break;
                    }
                case MediaType.Tv:
                    {
                        //var media = await _tmdbService.GetSeriesSummary(monkey.Id);
                        var media = await _tmdbService.GetTvShow(monkey.Id);

                        await Shell.Current.GoToAsync(nameof(SeriesDetailsPage), true, new Dictionary<string, object>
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
            Debug.WriteLine($"Navigation error: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShowVideoById(WatchableVisualMedia video)
    {
        if (IsBusy || video == null)
            return;

        //IsBusy = true;
        try
        {
            //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowVideoById: Type:{GetType()} videoId: {video.Id} video name: {video.Name}"));
            await Shell.Current.GoToAsync(nameof(VideoPage), true, new Dictionary<string, object>
            {
                { "ImagePath", video.Name }
            });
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
        //IsBusy = true;
        try
        {
            //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowImage: {media.Id} {media.Name}"));
            await Shell.Current.GoToAsync(nameof(FullScreenImagesPage), true, new Dictionary<string, object>
            {
                { "Media", Tuple.Create(media, media.Image, MediaType.People) }
            });
        }
        finally
        {
            //IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShowMovieImage(WatchableVisualMedia media)
    {
        if (media?.Name != null || string.IsNullOrWhiteSpace(media?.Image))
            return;
        //IsBusy = true;
        try
        {
            //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowImage: {media.Id} {media.Name}"));
            await Shell.Current.GoToAsync(nameof(FullScreenImagesPage), true, new Dictionary<string, object>
            {
                { "Media", Tuple.Create(media, media.Image, MediaType.Movie) }
            });
        }
        finally
        {
            //IsBusy = false;
        }
    }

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
