using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Movieverse.Pages;
using System.Security.Cryptography;
using AsyncAwaitBestPractices;
using TMDbLib.Objects.TvShows;
using CommunityToolkit.Mvvm.ComponentModel;
using Movieverse.Models;
using CommunityToolkit.Mvvm.Input;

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
    [ObservableProperty] private string _image;

	public SeasonDetailsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService) : base(
        tmdbService, connectivity, oClient, storageService)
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

    [RelayCommand]
    private void Appearing()
    {
        IsBusy = true;
        try
        {
            if (!_dataLoaded)
            {
				Refresh();
                _dataLoaded = true;
            }
            // This means we are being navigated to
            else if (!_isNavigatedTo)
            {
                //Refresh();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Refresh()
    {
        try
        {
            IsRefreshing = true;
            IsBusy = true;
            LoadData();
        }
        finally
        {
            IsRefreshing = false;
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void NavigatedTo() =>
           _isNavigatedTo = true;

    [RelayCommand]
    private void NavigatedFrom() =>
        _isNavigatedTo = false;

    protected override WatchableVisualMedia CreateWatchableMedia()
	{
		return new WatchableVisualMedia
		{
			Id = PageParams.SeriesId,
			SeriesName = PageParams.SeriesName,
			Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), PageParams.SeriesBackdrop),
			Name = PageParams.Season.Name,
			SeasonNumber = PageParams.Season.SeasonNumber,
			MediaType = MediaType.Season,
			Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), PageParams.Season.PosterPath)
		};
	}

    protected void LoadData()
    {
	    var Media = PageParams.Season;
	    //Series = PageParams.SeriesId;
	    //Season = PageParams.Season;
	    //AllEpisodes = Media.Episodes;
	    ReleaseYear = Media.AirDate.HasValue ? Media.AirDate.Value.Year.ToString() : "";

	    Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), Media.PosterPath);
		Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), PageParams.SeriesBackdrop);
		WatchlistIconSource = _storageService.IsWatchlist((int)Media.Id, MediaType.Season) ?
			"bookmark_filled" : "bookmark";

		HistoryIconSource = _storageService.IsHistory((int)Media.Id, MediaType.Season) ?
			"history_filled" : "history";

        ResetLists();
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
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }

 //   [RelayCommand]
 //   private async Task LoadMoreSimilar()
 //   {
 //       //IsBusy = true;
 //       //foreach (var monkey in await tmdbService.GetSimilarAsync(Media.Id, ++_similarPage))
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