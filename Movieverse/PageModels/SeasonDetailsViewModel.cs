using CommunityToolkit.Mvvm.ComponentModel;
using Movieverse.Models;

namespace Movieverse.PageModels;

[QueryProperty(nameof(PageParams), nameof(PageParams))]
public partial class SeasonDetailsPageModel : DetailViewModel
{
    //public ObservableCollection<ReviewResult> Reviews { get; } = new();
    //private readonly StorageService _storageService;

    //private int _castPage = 1;
    //[ObservableProperty] private bool _containsTrailer;
    //[ObservableProperty] private string _historyIconSource = "history";
    //[ObservableProperty] private TvSeason _media;
    [ObservableProperty] private PageParams _pageParams;
    //private int _similarPage = 1;
    //[ObservableProperty] private string _watchlistIconSource = "bookmark";
    [ObservableProperty] private string _releaseYear;
    [ObservableProperty] private string _releaseDate;
    [ObservableProperty] private string _image;

    public SeasonDetailsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, IInAppReviewService reviewService, ISettingsService settingsService) : base(tmdbService, connectivity, oClient, storageService, reviewService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { nameof(Casts), Casts },
            { nameof(Videos), Videos },
            { nameof(Episodes), Episodes }
        };
    }

    public ObservableRangeCollection<WatchableVisualMedia> Casts { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Videos { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> Episodes { get; } = new();

    protected override void ResetLists()
    {
        base.ResetLists();
        Casts.Clear();
        Videos.Clear();
        Episodes.Clear();
    }

    protected override WatchableVisualMedia CreateWatchableMedia()
    {
        return new WatchableVisualMedia
        {
            Id = PageParams.SeriesId,
            SeriesName = PageParams.SeriesName,
            //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), PageParams.SeriesBackdrop),
            Name = PageParams.Season.Name,
            SeasonNumber = PageParams.Season.SeasonNumber,
            MediaType = MediaType.Season,
            //Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), PageParams.Season.PosterPath)
            Image = MediaMapper.Img(ImageType.Poster, PageParams.Season.PosterPath),
            Backdrop = MediaMapper.Backdrop(PageParams.SeriesBackdrop, highRes: true)  // original
        };
    }

    protected override async Task LoadData()
    {
        var Media = PageParams.Season;
        ReleaseYear = Media.AirDate.HasValue ? Media.AirDate.Value.Year.ToString() : "";
        ReleaseDate = Media.AirDate.HasValue ? Media.AirDate.Value.ToString("dd-MMM-yyyy") : "";

        Image = MediaMapper.Img(ImageType.Poster, Media.PosterPath);
        Backdrop = MediaMapper.Backdrop(PageParams.SeriesBackdrop, highRes: true);  // original

        //Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), Media.PosterPath);
        //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), PageParams.SeriesBackdrop);
        //WatchlistIconSource = _storageService.InCollection(GetWatchlistCollection(MediaType.Season), Media.Id).GetAwaiter().GetResult()
        //    ? "bookmark_filled"
        //    : "bookmark";
        //HistoryIconSource = _storageService.InCollection(GetHistoryCollection(MediaType.Season), Media.Id).GetAwaiter().GetResult()
        //    ? "history_filled"
        //    : "history";

        ResetLists();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "Cast",
            Container = Casts,
            Page = nameof(Casts),
            Items = Media.Credits.Cast.ToMediaList().ToList()
        });
        mediaLists.Add(new MediaList
        {
            Title = "Videos",
            Container = Videos,
            Page = nameof(Videos),
            Items = Transformer.Instance.ToMediaList(Media.Videos.Results)
        }); //new() { Title = "Seasons", Page = "Seasons", SyncFetch = true, SyncItems = Media.Seasons},
        mediaLists.Add(new MediaList
        {
            Title = "Episodes",
            Container = Episodes,
            Page = nameof(Episodes),
            Items = Media.Episodes.ToMediaList(PageParams.SeriesId, PageParams.SeriesName, Media).ToList()
        });
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in mediaLists.Where(l => l.Items != null))
            list.Container.AddRange(list.Items);
    }

    //   [RelayCommand]
    //   private async Task LoadMoreSimilar()
    //   {
    //       //IsBusy = true;
    //       //foreach (var monkey in await _tmdbService.GetSimilarAsync(Media.Id, ++_similarPage))
    //       //	Similar.Add(monkey);
    //       //IsBusy = false;
    //   }

    //   [RelayCommand]
    //   private void AddToWatchlist()
    //   {
    //	if (!_storageService.IsWatchlist(Series.Id))
    //	{
    //		_storageService.AddToWatchList(Series);
    //		WatchlistIconSource = Application.Current.RequestedTheme == AppTheme.Light ? "bookmark_filled_light" : "bookmark_filled_dark";
    //		ShowSnackBar($"'{Series.Name}' added to watchlist");
    //	}
    //	else
    //	{
    //		_storageService.RemoveFromWatchList(Series);
    //		WatchlistIconSource = "bookmark";
    //		//BtnBookmark.Source = "bookmark";
    //		ShowSnackBar($"'{Series.Name}' removed from watchlist");
    //	}
    //	Globals.WatchlistReloadRequired = true;
    //}

    //   private void ShowSnackBar(string message)
    //   {
    //       var cancellationTokenSource = new CancellationTokenSource();

    //       var snackbarOptions = new SnackbarOptions
    //       {
    //           BackgroundColor = Application.Current.RequestedTheme == AppTheme.Light
    //               ? GetResource("LightThemeShade") as Color
    //               : GetResource("DarkThemeShade") as Color,

    //           TextColor = Application.Current.RequestedTheme == AppTheme.Light
    //               ? GetResource("LabelText") as Color
    //               : GetResource("LabelTextDark") as Color,

    //           ActionButtonTextColor = Application.Current.RequestedTheme == AppTheme.Light
    //               ? GetResource("Primary") as Color
    //               : GetResource("PrimaryDark") as Color,
    //           CornerRadius = new CornerRadius(30)
    //       };

    //	var snackBar = Snackbar.Make(message,
    //		//actionButtonText: "See List",
    //		//   action: () => { ((AppShell)App.Current.MainPage).SwitchtoTab((int)Tabs.Watchlist); },
    //		visualOptions: snackbarOptions);

    //	snackBar.Show(cancellationTokenSource.Token);
    //   }

    //   protected object GetResource(string v)
    //   {
    //       var hasValue = Application.Current.Resources.TryGetValue(v, out var primaryColor);
    //       return primaryColor;
    //   }

    //   [RelayCommand]
    //   private void GoToTmdb()
    //   {
    //    Browser.Default.OpenAsync($"https://www.themoviedb.org/tv/{PageParams.Season.Id}", BrowserLaunchMode.SystemPreferred)
    //	    .SafeFireAndForget();
    //   }

    //   [RelayCommand]
    //   private void GoToImdb()
    //   {
    //    //if (!string.IsNullOrWhiteSpace(Media.ImdbId))
    //    //	Browser.Default.OpenAsync($"https://www.imdb.com/title/{Media.ImdbId}", BrowserLaunchMode.SystemPreferred).SafeFireAndForget();
    //   }

    //   [RelayCommand]
    //   private void AddToHistory()
    //   {
    //	if (!_storageService.IsHistory(Series.Id))
    //	{
    //		_storageService.AddToHistory(Series);
    //		HistoryIconSource = Application.Current.RequestedTheme == AppTheme.Light
    //			? "history_filled_light"
    //			: "history_filled_dark";
    //		ShowSnackBar($"'{Series.Name}' added to history");
    //	}
    //	else
    //	{
    //		_storageService.RemoveFromHistory(Series);
    //		HistoryIconSource = "history";
    //		//BtnBookmark.Source = "bookmark";
    //		ShowSnackBar($"'{Series.Name}' removed from history");
    //	}

    //	Globals.WatchlistReloadRequired = true;
    //   }
}