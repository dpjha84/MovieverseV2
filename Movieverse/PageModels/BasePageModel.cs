using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Platform;
using Movieverse.Models;
//using Plugin.MauiMTAdmob;
using System.Diagnostics;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.TvShows;

//using Sentry;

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
    protected readonly IConnectivity connectivity;
    protected readonly OClient oClient;
    protected readonly StorageService _storageService;

    protected readonly TmdbService tmdbService;
    protected bool _dataLoaded;
    protected bool _isNavigatedTo;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private bool _mainTrailerAvailable = true;

    [ObservableProperty] private string _pageTitle = "list";

    [ObservableProperty] private string _title;

    [ObservableProperty] private string _viewType = "grid";
    [ObservableProperty] private string _backdrop;
    [ObservableProperty] private int _tvShowId;


    protected List<MediaList> mediaLists = new();
    protected Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>> pageToDataMapping;

    protected BasePageModel()
    {
    }

    protected BasePageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService)
    {
        this.tmdbService = tmdbService;
        this.connectivity = connectivity;
        this.oClient = oClient;
        _storageService = storageService;
    }

    public bool IsNotBusy => !IsBusy;
    public ObservableRangeCollection<MediaList> MovieListsToDisplay { get; } = new();

    //[RelayCommand]
    //private async Task Search()
    //{
    //    await Shell.Current.GoToAsync(nameof(TestPage));
    //}

    protected virtual void ResetLists()
    {
        mediaLists.Clear();
        MovieListsToDisplay.Clear();
    }

    //protected virtual Task FillMediaLists()
    //{
    //    return Task.FromResult(mediaLists);
    //}

    //protected virtual async Task LoadData()
    //{
    //}

    
  //  [RelayCommand]
  //  public virtual async Task InitAsync()
  //  {
	 //   if (LocalCache.Instance.Get("welcomePageSeen") != "true")
	 //   {
		//    await Shell.Current.GoToAsync(nameof(WelcomePage), true);
		//    return;
	 //   }

		//if (this is not MoviesViewModel && !CrossMauiMTAdmob.Current.IsInterstitialLoaded())
	 //   {
		//	CrossMauiMTAdmob.Current.LoadInterstitial("ca-app-pub-9351754143985661/8006168632");
		//}
		////var client = new TraktClient("f454d5cb34222c4e94533b31858d7c4a7a13facb038b3bfce33c96903b12cad8", "9f16fd3d48f3680fa9027e47f5ace48359b72b88cea533a57138de2d0e530d9f");
		////string authorizationUrl = client.Authentication.CreateAuthorizationUrl();
		////var code = "648F23A1";
		////TraktResponse<ITraktAuthorization> authorizationResponse = await client.Authentication.GetAuthorizationAsync(code);

		////var settings = await client.Users.GetSettingsAsync();

		////var movies = await client.Users.GetWatchedMoviesAsync(settings.Value.User.Username);

		////movies.Value.ToList().ForEach(x => Console.WriteLine(x.Movie.Title));

		//if (IsBusy)
  //          return;
  //      IsBusy = true;
  //      //IsRefreshing = false;

  //      var sw = Stopwatch.StartNew();
  //      try
  //      {
  //          //SentryHelper.Send(() => SentrySdk.CaptureMessage($"Init page: {GetType()}"));

  //  //        if (connectivity.NetworkAccess != NetworkAccess.Internet)
  //  //        {
  //  //            MainThread.BeginInvokeOnMainThread(async () =>
  //  //                await Shell.Current.DisplayAlert("No connectivity!", "Please check internet and try again.", "OK"));
		//		//await Shell.Current.GoToAsync("..", true);
  //  //            return;
  //  //        }

  //          ResetLists();

  //          await LoadData();
  //          await FillMediaLists();

  //          MovieListsToDisplay.AddRange(mediaLists);
  //          foreach (var list in MovieListsToDisplay)
  //              if (list.Items != null)
  //                  list.Container.AddRange(list.Items);
  //          //}).SafeFireAndForget();
  //      }
  //      catch (Exception ex)
  //      {
	 //       if (connectivity.NetworkAccess != NetworkAccess.Internet)
	 //       {
		//        MainThread.BeginInvokeOnMainThread(async () =>
		//	        await Shell.Current.DisplayAlert("No connectivity!", "Please check internet and try again.", "OK"));
		//        await Shell.Current.GoToAsync("..", true);
	 //       }
	 //       else
	 //       {
		//        SentryHelper.SendException(ex);
		//        await Shell.Current.DisplayAlert("Something went wrong!", "Please try to open the app again.", "OK");
	 //       }
  //      }
  //      finally
  //      {
  //          ToastHelper.Show($"Network time: {sw.ElapsedMilliseconds} ms");
  //          IsBusy = false;
  //          IsRefreshing = false;
  //          HideKeyboard();
  //      }
  //  }

    [RelayCommand]
    private async Task Back()
    {
        await Shell.Current.GoToAsync("..", true);
    }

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
            var data = await tmdbService.DiscoverMoviesAsync(genreId: item.Id);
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
    private async Task Home()
    {
	    await Shell.Current.Navigation.PopToRootAsync(true);
		((AppShell)App.Current.MainPage).SwitchtoTab(0);
	}

	protected Dictionary<string, object>? GetPageParameters(string page)
    {
        var data = pageToDataMapping[page];
        return new Dictionary<string, object> { { "Items", data } };
        return null;
    }

    [RelayCommand]
    private async Task GoToPage(string page)
    {
        if (IsBusy || string.IsNullOrWhiteSpace(page))
            return;
        IsBusy = true;
        try
        {
            var queryParams = GetPageParameters(page);
            //SentryHelper.Send(() => SentrySdk.CaptureMessage($"GoToPage: {GetType()} {page}"));
            if (queryParams == null)
                await Shell.Current.GoToAsync(page, true);
            else
                await Shell.Current.GoToAsync(nameof(ItemsPage), true, queryParams);
        }
        finally
        {
            IsBusy = false;
        }
    }

    //[RelayCommand]
    //private async Task GoToImagesPage(MediaList list)
    //{
    //    if (IsBusy || string.IsNullOrWhiteSpace(list.Page))
    //        return;
    //    //IsBusy = true;
    //    try
    //    {
    //        await Shell.Current.GoToAsync(nameof(FullScreenImagesPage), true, new Dictionary<string, object>
    //        {
    //            { "Person", await tmdbService.GetPersonAsync(list.MediaId) }
    //        });
    //    }
    //    finally
    //    {
    //        //IsBusy = false;
    //    }
    //}

    [RelayCommand]
    protected async Task GoToDetails(WatchableVisualMedia monkey)
    {
        if (IsBusy || monkey == null || monkey.Id == 0 || monkey.Name == null)
            return;
        IsBusy = true;
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Theme: {Application.Current?.RequestedTheme}, Goto page: {monkey.MediaType} - {monkey.Name}"));
        var sw = Stopwatch.StartNew();
        try
        {
            if (this is SearchViewModel) StorageService.AddToSearchHistory(monkey);

    //        if (CrossMauiMTAdmob.Current.IsInterstitialLoaded() && _storageService.ShouldShowAd())
    //        {
	   //         CrossMauiMTAdmob.Current.ShowInterstitial();
				//CrossMauiMTAdmob.Current.OnInterstitialOpened += (sender, args) => _storageService.SetLastAdShownTime();
    //        }

			switch (monkey.MediaType)
            {
                case MediaType.Movie:
                    {
                        var media = await tmdbService.GetMovieAsync(monkey.Id);
                        await Shell.Current.GoToAsync(nameof(DetailsPage), true, new Dictionary<string, object>
                    {
                        { nameof(Media), media }
                    });
                        break;
                    }
                case MediaType.Tv:
                    {
                        //var media = await tmdbService.GetSeriesSummary(monkey.Id);
                        var media = await tmdbService.GetTvShow(monkey.Id);

                        await Shell.Current.GoToAsync(nameof(SeriesDetailsPage), true, new Dictionary<string, object>
                                {
                                    { nameof(Media), media }
                                });
                        break;
                    }
                case MediaType.Season:
                    {
                        //var media = await tmdbService.GetSeriesSummary(monkey.Id);
                        var season = await tmdbService.GetSeason(monkey.Id, monkey.SeasonNumber);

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
                        //var media = await tmdbService.GetSeriesSummary(monkey.Id);
                        var season = await tmdbService.GetSeason(monkey.SeriesId, monkey.SeasonNumber);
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
                                    { "Person", await tmdbService.GetPersonAsync(monkey.Id) }
                                });
                    break;
                default:
                    Console.WriteLine("Media type not known");
                    break;
            }
        }
        catch (Exception ex)
        {
            SentryHelper.SendException(ex);
            await Shell.Current.DisplayAlert("Something went wrong!", "Please check your internet and try to open the app again.", "OK");
        }
        finally
        {
            //ToastHelper.Show($"GotoDetails time: {sw.ElapsedMilliseconds} ms");
            IsBusy = false;
        }
    }

    //[RelayCommand]
    //private async Task ShowVideo(WatchableVisualMedia media)
    //{
    //    if (IsBusy || media == null)
    //        return;
    //    //IsBusy = true;
    //    try
    //    {
    //        //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowVideo: {media.Id} {media.Name}"));
    //        var videos = media.MediaType == MediaType.Movie
    //            ? await tmdbService.GetTrailersAsync(media.Id)
    //            : await tmdbService.GetSeriesTrailersAsync(media.Id);

    //        var video = videos.FirstOrDefault();
    //        if (video == null)
    //        {
    //            //if (media.Backdrop == null || media.Backdrop.Contains("noposter"))
    //            //{
    //            //SetTrailerVisibility(false);
    //            //}
    //            //await Shell.Current.GoToAsync(nameof(FullScreenImagePage), true, new Dictionary<string, object>
    //            //{
    //            // { "ImagePath", media.Backdrop }
    //            //});
    //        }
    //        else
    //        {
    //            await Shell.Current.GoToAsync(nameof(VideoPage), true, new Dictionary<string, object>
    //            {
    //                { "ImagePath", video?.Name }
    //            });
    //        }
    //    }
    //    finally
    //    {
    //        //IsBusy = false;
    //    }
    //}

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
    private async Task ShowImage(VisualMedia media)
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

    //[RelayCommand]
    //private async Task ShowMovieImage(VisualMedia media)
    //{
    //    if (media?.Name != null || string.IsNullOrWhiteSpace(media?.Image))
    //        return;
    //    //IsBusy = true;
    //    try
    //    {
    //        //SentryHelper.Send(() => SentrySdk.CaptureMessage($"ShowImage: {media.Id} {media.Name}"));
    //        await Shell.Current.GoToAsync(nameof(FullScreenImagesPage), true, new Dictionary<string, object>
    //        {
    //            { "Media", Tuple.Create(media, media.Image, MediaType.Movie) }
    //        });
    //    }
    //    finally
    //    {
    //       //IsBusy = false;
    //    }
    //}

    protected void HideKeyboard()
    {
#if ANDROID
		if (Platform.CurrentActivity?.CurrentFocus != null)
		{
			Platform.CurrentActivity.HideKeyboard(Platform.CurrentActivity.CurrentFocus);
		}
#endif
    }
}