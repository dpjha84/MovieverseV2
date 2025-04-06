using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using Movieverse.Pages;
using TMDbLib.Objects.People;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

[QueryProperty("Person", "Person")]
public partial class CastDetailsViewModel : BasePageModel
{
    [ObservableProperty] private string _birthDay;
    [ObservableProperty] private string _favoriteIconSource = "heart";
    [ObservableProperty] private string _image;
    [ObservableProperty] private Person _person;
    

    public CastDetailsViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService) : base(
        tmdbService, connectivity, oClient, storageService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { nameof(CastMovies), CastMovies },
            { nameof(CastTvShows), CastTvShows },
            { nameof(CastImages), CastImages }
        };
    }

    public ObservableRangeCollection<WatchableVisualMedia> CastMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> CastTvShows { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> CastImages { get; } = new();

    [RelayCommand]
    private void Appearing()
    {
        IsBusy = true;
        try
        {
            if (!_dataLoaded)
            {
                //await tmdbService.Init();
                _dataLoaded = true;
                Refresh();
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

    protected void LoadData()
    {
        BirthDay = Person.Birthday.HasValue ? Person.Birthday.Value.ToString("dd-MMM-yyyy") : "";
        FavoriteIconSource = _storageService.IsFavorite(Person.Id)
            ? "heart_filled"
            : "heart";
        Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Profile), Person.ProfilePath);
        //Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), Person.Backdrop);
        ResetLists();
        mediaLists.Add(new MediaList
        {
            MediaId = Person.Id,
            Title = "Images",
            Tag = "People",
            Page = nameof(CastImages),
            Container = CastImages,
            Items = Person.Images.Profiles.Select(x =>
                new WatchableVisualMedia
                {
                    Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Profile), x.FilePath),
                    Name = Person.Name,
                    ExtraInfo = Person.Birthday.HasValue ? Person.Birthday.Value.ToString("dd-MMM-yyyy") : "",
                    MediaType = MediaType.People
                }).ToList()
        });
        mediaLists.Add(new MediaList
        {
            MediaId = Person.Id,
            Title = "Movies",
            Page = nameof(CastMovies),
            Items = Person.MovieCredits.Cast.OrderByDescending(x => x.ReleaseDate).Select(x =>
                new WatchableVisualMedia
                {
                    Id = x.Id,
                    Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), x.PosterPath),
                    Name = x.Title,
                    ExtraInfo = x.ReleaseDate.HasValue ? x.ReleaseDate.Value.Year.ToString() : "",
                    MediaType = MediaType.Movie
                }).ToList(),
            Container = CastMovies
        });
        mediaLists.Add(new MediaList
        {
            MediaId = Person.Id,
            Title = "TV Shows",
            Page = nameof(CastTvShows),
            Items = Person.TvCredits.Cast.OrderByDescending(x => x.FirstAirDate).Select(x =>
                new WatchableVisualMedia
                {
                    Id = x.Id,
                    Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), x.PosterPath),
                    Name = x.OriginalName,
                    ExtraInfo = x.FirstAirDate.HasValue ? x.FirstAirDate.Value.Year.ToString() : "",
                    MediaType = MediaType.Tv
                }).ToList(),
            Container = CastTvShows
        });
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }

    [RelayCommand]
    private void AddToFavorite()
    {
        if (!_storageService.IsFavorite(Person.Id))
        {
            _storageService.AddToFavorites(Transformer.Instance.ToWatchableVisualMedia(Person));
            FavoriteIconSource = "heart_filled";
            ShowSnackBar($"'{Person.Name}' added to favorites");
        }
        else
        {
            _storageService.RemoveFromFavorites(Transformer.Instance.ToWatchableVisualMedia(Person));
            FavoriteIconSource = "heart";
            //BtnBookmark.Source = "bookmark";
            ShowSnackBar($"'{Person.Name}' removed from favorites");
        }

        Globals.WatchlistReloadRequired = true;
    }

    private void ShowSnackBar(string message)
    {
        var cancellationTokenSource = new CancellationTokenSource();

        var snackbarOptions = new SnackbarOptions
        {
            BackgroundColor = Application.Current.RequestedTheme == AppTheme.Light
                ? GetResource("LightThemeShade") as Color
                : GetResource("DarkThemeShade") as Color,

            TextColor = Application.Current.RequestedTheme == AppTheme.Light
                ? GetResource("LabelText") as Color
                : GetResource("LabelTextDark") as Color,

            ActionButtonTextColor = Application.Current.RequestedTheme == AppTheme.Light
                ? GetResource("Primary") as Color
                : GetResource("PrimaryDark") as Color,
            CornerRadius = new CornerRadius(30)
        };

		var snackBar = Snackbar.Make(message,
			//actionButtonText: "See List",
			//   action: () => { ((AppShell)App.Current.MainPage).SwitchtoTab((int)Tabs.Watchlist); },
			visualOptions: snackbarOptions);

		snackBar.Show(cancellationTokenSource.Token);
    }

    protected object GetResource(string v)
    {
        var hasValue = Application.Current.Resources.TryGetValue(v, out var primaryColor);
        return primaryColor;
    }

    protected override void ResetLists()
    {
        base.ResetLists();
        CastMovies.Clear();
        CastImages.Clear();
        CastTvShows.Clear();
    }
}