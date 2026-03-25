using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

[QueryProperty(nameof(EpPageParams), nameof(EpPageParams))]
public partial class EpisodeDetailsPageModel : DetailViewModel
{
    [ObservableProperty] private EpPageParams _epPageParams;
    [ObservableProperty] private string _parent;
    [ObservableProperty] private string _image;
    [ObservableProperty] private string _duration;
    [ObservableProperty] private string _overview;

    public EpisodeDetailsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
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
        base.ResetLists(); // Clears MovieListsToDisplay
        Casts.Clear();
        Videos.Clear();
        Episodes.Clear();
    }

    protected override WatchableVisualMedia CreateWatchableMedia()
    {
        var ep = EpPageParams.Episode;
        return new WatchableVisualMedia
        {
            Id = ep.Id,
            Name = ep.Name,
            MediaType = MediaType.Episode,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), ep.StillPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), ep.StillPath),
            EpisodeNumber = ep.EpisodeNumber,
            SeasonNumber = ep.SeasonNumber,
            SeriesId = EpPageParams.SeriesId,
            SeriesName = EpPageParams.SeriesName,
        };
    }

    protected override async Task LoadData()
    {
        var ep = EpPageParams.Episode;

        // 1. Basic Metadata
        ReleaseDate = ep.AirDate?.ToString("dd-MMM-yyyy") ?? "N/A";
        ReleaseYear = ep.AirDate?.Year.ToString() ?? "";
        Parent = $"Season {ep.SeasonNumber} / Episode {ep.EpisodeNumber}";
        Duration = $"{ep.Runtime} min";
        Overview = ep.Overview;

        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), EpPageParams.SeasonPosterPath);
        Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), ep.StillPath);

        // 2. Async Storage Check (Fixes UI Freezing)
        var watchlistExists = await _storageService.InCollection(GetWatchlistCollection(MediaType.Episode), ep.Id);
        WatchlistIconSource = watchlistExists ? "bookmark_filled" : "bookmark";

        var historyExists = await _storageService.InCollection(GetHistoryCollection(MediaType.Episode), ep.Id);
        HistoryIconSource = historyExists ? "history_filled" : "history";

        // 3. Lists Setup
        ResetLists();
        var tempLists = new List<MediaList>();

        if (ep.GuestStars?.Any() == true)
        {
            tempLists.Add(new MediaList
            {
                Title = "Guest Stars",
                Container = Casts,
                Page = nameof(Casts),
                Items = ep.GuestStars.ToMediaList().ToList()
            });
        }

        // 4. Update UI
        foreach (var list in MovieListsToDisplay)
        {
            MovieListsToDisplay.Add(list);
            if (list.Items != null)
                list.Container.AddRange(list.Items);
            await Task.Yield();
            await Task.Delay(50);
        }
    }
}
