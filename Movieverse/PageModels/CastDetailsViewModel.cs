using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;
using TMDbLib.Objects.People;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

[QueryProperty(nameof(Person), nameof(Person))]
public partial class CastDetailsViewModel : BasePageModel
{
    [ObservableProperty] private string _birthDay;
    [ObservableProperty] private string _favoriteIconSource = "heart";
    [ObservableProperty] private string _image;
    [ObservableProperty] private Person _person;

    public CastDetailsViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, ISettingsService settingsService) : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { nameof(CastMovies), CastMovies },
            { nameof(CastTvShows), CastTvShows },
            { nameof(CastImages), CastImages }
        };
    }
    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        WeakReferenceMessenger.Default.Unregister<FavoriteListChangedMessage>(this);
    }

    public ObservableRangeCollection<WatchableVisualMedia> CastMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> CastTvShows { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> CastImages { get; } = new();

    protected override async Task LoadData()
    {
        // 1. Map simple properties
        BirthDay = Person.Birthday?.ToString("dd-MMM-yyyy") ?? "Unknown";
        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), Person.ProfilePath);

        // 2. Async check for favorite status (NO .GetAwaiter().GetResult())
        bool isFav = await _storageService.InCollection(StorageService.FavoritePeople, Person.Id);
        FavoriteIconSource = isFav ? "heart_filled" : "heart";

        // 3. Clear lists before re-filling
        ResetLists();
        var tempLists = new List<MediaList>();

        // Images
        if (Person.Images?.Profiles?.Any() == true)
        {
            tempLists.Add(new MediaList
            {
                Title = "Images",
                Page = nameof(CastImages),
                Container = CastImages,
                Items = Person.Images.Profiles.Select(x => new WatchableVisualMedia
                {
                    Id = Person.Id,
                    Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.FilePath),
                    MediaType = MediaType.People
                }).ToList()
            });
        }

        // Movies
        if (Person.MovieCredits?.Cast?.Any() == true)
        {
            tempLists.Add(new MediaList
            {
                Title = "Movies",
                Page = nameof(CastMovies),
                Container = CastMovies,
                Items = Person.MovieCredits.Cast
                    .OrderByDescending(x => x.ReleaseDate)
                    .Select(x => new WatchableVisualMedia
                    {
                        Id = x.Id,
                        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.PosterPath),
                        Name = x.Title,
                        ExtraInfo = x.ReleaseDate?.Year.ToString() ?? "",
                        MediaType = MediaType.Movie
                    }).ToList()
            });
        }

        // TV
        if (Person.TvCredits?.Cast?.Any() == true)
        {
            tempLists.Add(new MediaList
            {
                Title = "TV Shows",
                Page = nameof(CastTvShows),
                Container = CastTvShows,
                Items = Person.TvCredits.Cast
                    .OrderByDescending(x => x.FirstAirDate)
                    .Select(x => new WatchableVisualMedia
                    {
                        Id = x.Id,
                        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), x.PosterPath),
                        Name = x.Name,
                        ExtraInfo = x.FirstAirDate?.Year.ToString() ?? "",
                        MediaType = MediaType.Tv
                    }).ToList()
            });
        }

        // 4. Update Collections
        //MovieListsToDisplay.AddRange(tempLists);
        foreach (var list in MovieListsToDisplay)
        {
            MovieListsToDisplay.Add(list);
            if (list.Items != null)
                list.Container.AddRange(list.Items);
            await Task.Yield();
            await Task.Delay(50);
        }
    }

    [RelayCommand]
    private async Task AddToFavorite()
    {
        var media = Transformer.Instance.ToWatchableVisualMedia(Person);
        bool isFav = await _storageService.InCollection(StorageService.FavoritePeople, Person.Id);

        if (!isFav)
        {
            await _storageService.AddToStorage(StorageService.FavoritePeople, media);
            FavoriteIconSource = "heart_filled";
            ShowSnackBar($"'{Person.Name}' added to favorites");
        }
        else
        {
            await _storageService.RemoveFromStorage(StorageService.FavoritePeople, media);
            FavoriteIconSource = "heart";
            ShowSnackBar($"'{Person.Name}' removed from favorites");
        }
        //await _settingsService.Initialization;
        _settingsService.LastDataChangedTime = DateTime.Now;
        WeakReferenceMessenger.Default.Send(new FavoriteListChangedMessage());
    }

    // Move this to BasePageModel eventually to avoid repetition
    private void ShowSnackBar(string message)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var snackBar = Snackbar.Make(message);
            await snackBar.Show();
        });
    }

    protected override void ResetLists()
    {
        base.ResetLists();
        CastMovies.Clear();
        CastImages.Clear();
        CastTvShows.Clear();
    }
}
