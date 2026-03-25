using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using System.Globalization;
using TMDbLib.Objects.General;
using TMDbLib.Objects.TvShows;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

[QueryProperty(nameof(Media), nameof(Media))]
public partial class SeriesDetailsViewModel : DetailViewModel
{
    [ObservableProperty] private TvShow _media;
    [ObservableProperty] private string _originalLanguage;
    [ObservableProperty] private string _genreText;
    [ObservableProperty] private string _releaseYear;
    [ObservableProperty] private int _watchProvidersCount;
    [ObservableProperty] private string _releaseDate;

    public SeriesDetailsViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, IInAppReviewService reviewService, ISettingsService settingsService) : base(tmdbService, connectivity, oClient, storageService, reviewService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { nameof(Casts), Casts },
            { nameof(Videos), Videos },
            { nameof(Recommended), Recommended },
            { nameof(Similar), Similar },
            { nameof(Seasons), Seasons }
        };
    }

    protected override WatchableVisualMedia CreateWatchableMedia()
    {
        return new WatchableVisualMedia
        {
            Id = Media.Id,
            Name = Media.Name,
            MediaType = MediaType.Tv,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), Media.PosterPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), Media.BackdropPath)
        };
    }

    public ObservableRangeCollection<WatchableVisualMedia> Casts { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Videos { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> Recommended { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> Similar { get; } = new();

    //public ObservableCollection<ReviewResult> Reviews { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Seasons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> GenreItems { get; } = new();

    protected override async Task LoadData()
    {
        OriginalLanguage = string.IsNullOrWhiteSpace(Media.OriginalLanguage)
            ? Media.OriginalLanguage
            : new CultureInfo(Media.OriginalLanguage).DisplayName;
        //ImdbRating = await _tmdbService.GetImdbRating(Media.ImdbId);
        var watchListexists = await _storageService.InCollection(GetWatchlistCollection(MediaType.Tv), Media.Id);
        WatchlistIconSource = watchListexists//.GetAwaiter().GetResult()
            ? "bookmark_filled"
            : "bookmark";
        var historyexists = await _storageService.InCollection(GetHistoryCollection(MediaType.Tv), Media.Id);
        HistoryIconSource = historyexists//.GetAwaiter().GetResult()
            ? "history_filled"
            : "history";

        //TvShowId = Media.Id;
        //Series = Transformer.Instance.ToWatchableVisualMedia(Media);
        //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), Media.BackdropPath);
        ReleaseYear = Media.FirstAirDate.HasValue ? Media.FirstAirDate.Value.Year.ToString() : "";
        ReleaseDate = Media.FirstAirDate.HasValue ? Media.FirstAirDate.Value.ToString("dd-MMM-yyyy") : "";

        GenreText = string.Join(", ", Media.Genres.Select(x => x.Name).Take(2));
        WatchProvidersCount = GetWatchProvidersCount();
        ResetLists();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "discover",
            Container = GenreItems,
            Items = Media.Genres.Select(x => new WatchableVisualMedia { Id = x.Id, Name = x.Name }).ToList()
        });
        mediaLists.Add(new MediaList
        {
            Title = "Cast",
            Page = nameof(Casts),
            Container = Casts,
            Items = Media.Credits != null ? Media.Credits.Cast.ToMediaList().ToList() : new List<WatchableVisualMedia>()
        });
        mediaLists.Add(new MediaList
        {
            Title = "Seasons",
            Container = Seasons,
            Page = nameof(Seasons),
            Items = Media.Seasons != null
                ? Media.Seasons.ToMediaList(Media.Id, Media.BackdropPath).ToList()
                : new List<WatchableVisualMedia>()
        });
        mediaLists.Add(new MediaList
        {
            Title = "Videos",
            Container = Videos,
            Page = nameof(Videos),
            Items = Media.Videos != null
                ? Transformer.Instance.ToMediaList(Media.Videos.Results)
                : new List<WatchableVisualMedia>()
        });
        mediaLists.Add(new MediaList
        {
            Title = "Recommended",
            Container = Recommended,
            Page = nameof(Recommended),
            Items = Media.Recommendations != null
                ? Media.Recommendations.Results.ToMediaList()
                : new List<WatchableVisualMedia>()
        });
        mediaLists.Add(new MediaList
        {
            Title = "Similar",
            Container = Similar,
            Page = nameof(Similar),
            Items = Media.Similar?.ToMediaList()
        });
        foreach (var list in MovieListsToDisplay)
        {
            MovieListsToDisplay.Add(list);
            if (list.Items != null)
                list.Container.AddRange(list.Items);
            await Task.Yield();
            await Task.Delay(50);
        }
    }

    protected override void ResetLists()
    {
        base.ResetLists();
        GenreItems.Clear();
        Casts.Clear();
        Seasons.Clear();
        Videos.Clear();
        Recommended.Clear();
        Similar.Clear();
    }

    private int GetWatchProvidersCount()
    {
        WatchProviders? wp = null;
        Media.WatchProviders?.Results?.TryGetValue(_settingsService.RegionCode, out wp);
        if (wp == null) return 0;

        wp.FlatRate ??= [];
        wp.Ads ??= [];
        wp.Buy ??= [];
        wp.Rent ??= [];
        wp.Free ??= [];

        var list = wp.FlatRate
            .Concat(wp.Free)
            .Concat(wp.Buy)
            .Concat(wp.Rent)
            .Concat(wp.Ads);

        return list.Select(x => x.ProviderName).Distinct().Count();
    }
    //[RelayCommand]
    //private async Task LoadMoreSimilar()
    //{
    //    //IsBusy = true;
    //    //foreach (var monkey in await _tmdbService.GetSimilarAsync(Media.Id, ++_similarPage))
    //    //	Similar.Add(monkey);
    //    //IsBusy = false;
    //}

    //  [RelayCommand]
    //  private void AddToWatchlist()
    //  {
    //      if (!_storageService.IsWatchlist(Media.Id, MediaType.Tv))
    //      {
    //          _storageService.AddToWatchList(Transformer.Instance.ToWatchableVisualMedia(Media));
    //          WatchlistIconSource = Application.Current.RequestedTheme == AppTheme.Light
    //              ? "bookmark_filled_light"
    //              : "bookmark_filled_dark";
    //          ShowSnackBar($"'{Media.Name}' added to watchlist");
    //      }
    //      else
    //      {
    //          _storageService.RemoveFromWatchList(Transformer.Instance.ToWatchableVisualMedia(Media));
    //          WatchlistIconSource = "bookmark";
    //          //BtnBookmark.Source = "bookmark";
    //          ShowSnackBar($"'{Media.Name}' removed from watchlist");
    //      }

    //      Globals.WatchlistReloadRequired = true;
    //  }

    //  private void ShowSnackBar(string message)
    //  {
    //      var cancellationTokenSource = new CancellationTokenSource();

    //      var snackbarOptions = new SnackbarOptions
    //      {
    //          BackgroundColor = Application.Current.RequestedTheme == AppTheme.Light
    //              ? GetResource("LightThemeShade") as Color
    //              : GetResource("DarkThemeShade") as Color,

    //          TextColor = Application.Current.RequestedTheme == AppTheme.Light
    //              ? GetResource("LabelText") as Color
    //              : GetResource("LabelTextDark") as Color,

    //          ActionButtonTextColor = Application.Current.RequestedTheme == AppTheme.Light
    //              ? GetResource("Primary") as Color
    //              : GetResource("PrimaryDark") as Color,
    //          CornerRadius = new CornerRadius(30)
    //      };

    //var snackBar = Snackbar.Make(message,
    //	//actionButtonText: "See List",
    //	//   action: () => { ((AppShell)App.Current.MainPage).SwitchtoTab((int)Tabs.Watchlist); },
    //	visualOptions: snackbarOptions);

    //snackBar.Show(cancellationTokenSource.Token);
    //  }

    //  protected object GetResource(string v)
    //  {
    //      var hasValue = Application.Current.Resources.TryGetValue(v, out var primaryColor);
    //      return primaryColor;
    //  }

    //  [RelayCommand]
    //  private void AddToHistory()
    //  {
    //      if (!_storageService.IsHistory(Media.Id, MediaType.Tv))
    //      {
    //          _storageService.AddToHistory(Transformer.Instance.ToWatchableVisualMedia(Media));
    //          HistoryIconSource = Application.Current.RequestedTheme == AppTheme.Light
    //              ? "history_filled_light"
    //              : "history_filled_dark";
    //          ShowSnackBar($"'{Media.Name}' added to history");
    //      }
    //      else
    //      {
    //          _storageService.RemoveFromHistory(Transformer.Instance.ToWatchableVisualMedia(Media));
    //          HistoryIconSource = "history";
    //          //BtnBookmark.Source = "bookmark";
    //          ShowSnackBar($"'{Media.Name}' removed from history");
    //      }

    //      Globals.WatchlistReloadRequired = true;
    //  }

    //  [RelayCommand]
    //  private void GoToTmdb()
    //  {
    //      Browser.Default.OpenAsync($"https://www.themoviedb.org/tv/{Media.Id}", BrowserLaunchMode.SystemPreferred)
    //          .SafeFireAndForget();
    //  }

    //  [RelayCommand]
    //  private void GoToImdb()
    //  {
    //      //if (!string.IsNullOrWhiteSpace(Media.ImdbId))
    //      //	Browser.Default.OpenAsync($"https://www.imdb.com/title/{Media.ImdbId}", BrowserLaunchMode.SystemPreferred).SafeFireAndForget();
    //  }
}