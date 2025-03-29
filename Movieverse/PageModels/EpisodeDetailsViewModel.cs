using System.Globalization;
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

[QueryProperty(nameof(EpPageParams), nameof(EpPageParams))]
public partial class EpisodeDetailsPageModel : DetailViewModel
{
    [ObservableProperty] private EpPageParams _epPageParams;
    [ObservableProperty] private string _releaseDate;
    [ObservableProperty] private string _parent;
	[ObservableProperty] private string _image;

	public EpisodeDetailsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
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
		    Id = EpPageParams.Episode.Id,
		    Name = EpPageParams.Episode.Name,
		    MediaType = MediaType.Episode,
		    Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), EpPageParams.Episode.StillPath),
			Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), EpPageParams.Episode.StillPath),
			EpisodeNumber = EpPageParams.Episode.EpisodeNumber,
			SeasonNumber = EpPageParams.Episode.SeasonNumber,
			SeriesId = EpPageParams.SeriesId,
			SeriesName = EpPageParams.SeriesName,
		};
    }


    protected void LoadData()
    {
	    var Media = EpPageParams.Episode;
	    //Series = PageParams.Series;
	    ReleaseDate = Media.AirDate.HasValue ? Media.AirDate.Value.ToString("dd-MMM-yyyy") : "";
		//Parent = $"{EpPageParams.SeriesName} / Season {Media.SeasonNumber} / Episode {Media.EpisodeNumber}";
		Parent = $"Season {Media.SeasonNumber} / Episode {Media.EpisodeNumber}";

		Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), EpPageParams.SeasonPosterPath);
		Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), Media.StillPath);
        //Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), Media.Backdrop);

        WatchlistIconSource = _storageService.IsWatchlist(Media.Id, MediaType.Episode) ? "bookmark_filled" : "bookmark";
        HistoryIconSource = _storageService.IsHistory(Media.Id, MediaType.Episode) ? "history_filled" : "history";
        ResetLists();
        mediaLists.Add(new MediaList
		{
			Title = "Guest Stars",
			Container = Casts,
			Page = nameof(Casts),
			Items = Media.GuestStars.ToMediaList().ToList()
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
	//	if (!_storageService.IsWatchlist(PageParams.Episode.Id))
	//	{
	//		_storageService.AddToWatchList(PageParams.Episode.ToMedia());
	//		WatchlistIconSource = Application.Current.RequestedTheme == AppTheme.Light ? "bookmark_filled_light" : "bookmark_filled_dark";
	//		ShowSnackBar("Episode added to watchlist");
	//	}
	//	else
	//	{
	//		_storageService.RemoveFromWatchList(PageParams.Episode.ToMedia());
	//		WatchlistIconSource = "bookmark";
	//		//BtnBookmark.Source = "bookmark";
	//		ShowSnackBar("Episode removed from watchlist");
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
	//    Browser.Default.OpenAsync($"https://www.themoviedb.org/tv/{PageParams.Episode.Id}", BrowserLaunchMode.SystemPreferred)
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
	//	if (!_storageService.IsHistory(PageParams.Episode.Id))
	//	{
	//		_storageService.AddToHistory(PageParams.Episode.ToMedia());
	//		HistoryIconSource = Application.Current.RequestedTheme == AppTheme.Light
	//			? "history_filled_light"
	//			: "history_filled_dark";
	//		ShowSnackBar("Episode added to history");
	//	}
	//	else
	//	{
	//		_storageService.RemoveFromHistory(PageParams.Episode.ToMedia());
	//		HistoryIconSource = "history";
	//		//BtnBookmark.Source = "bookmark";
	//		ShowSnackBar("Episode removed from history");
	//	}

	//	Globals.WatchlistReloadRequired = true;
 //   }
}