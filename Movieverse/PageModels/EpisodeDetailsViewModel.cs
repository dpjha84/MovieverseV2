using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Helpers;
using Movieverse.Models;
using System.Diagnostics;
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
    [ObservableProperty] private int _watchProvidersCount;

    public EpisodeDetailsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, IInAppReviewService reviewService, ISettingsService settingsService,
        IReleaseReminderService releaseReminderService, ReleaseReminderAnalytics releaseReminderAnalytics)
        : base(tmdbService, connectivity, oClient, storageService, reviewService, settingsService,
            releaseReminderService, releaseReminderAnalytics)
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
    public ObservableRangeCollection<WatchProvider1> WatchProviders { get; } = new();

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
            Image = MediaMapper.Img(ep.StillPath),
            Backdrop = MediaMapper.Backdrop(ep.StillPath, highRes: true),
            EpisodeNumber = (int)ep.EpisodeNumber,
            SeasonNumber = ep.SeasonNumber,
            SeriesId = EpPageParams.SeriesId,
            SeriesName = EpPageParams.SeriesName,
        };
    }

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        var ep = EpPageParams.Episode;

        // 1. Basic Metadata
        ReleaseDate = ep.AirDate?.ToString("dd-MMM-yyyy") ?? "N/A";
        ReleaseYear = ep.AirDate?.Year.ToString() ?? "";
        Parent = $"Season {ep.SeasonNumber} / Episode {ep.EpisodeNumber}";
        Duration = $"{ep.Runtime} min";
        Overview = ep.Overview;

        Image = MediaMapper.Img(EpPageParams.SeasonPosterPath);
        Backdrop = MediaMapper.Backdrop(ep.StillPath, highRes: true);  // original

        //Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), EpPageParams.SeasonPosterPath);
        //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), ep.StillPath);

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
        MovieListsToDisplay.AddRange(tempLists);
        foreach (var list in tempLists.Where(l => l.Items != null))
            list.Container.AddRange(list.Items);

        var watchlistTask = _storageService.InCollection(GetWatchlistCollection(MediaType.Episode), EpPageParams.SeriesId);
        var historyTask = _storageService.InCollection(GetHistoryCollection(MediaType.Tv), EpPageParams.SeriesId);
        var providersTask = _tmdbService.GetWatchProvidersAsync(EpPageParams.SeriesId, isTvShow: true);

        await Task.WhenAll(watchlistTask, historyTask, providersTask);

        WatchlistIconSource = watchlistTask.Result ? "bookmark_filled" : "bookmark";
        HistoryIconSource = historyTask.Result ? "history_filled" : "history";

        var providers = providersTask.Result;
        if (providers?.Any() == true)
        {
            Debug.WriteLine($"First provider: {providers[0].ProviderName} - {providers[0].LogoUrl}");
            WatchProviders.AddRange(providers);
            WatchProvidersCount = providers.Count;
        }
    }

    //[RelayCommand]
    //private async Task OpenProvider(WatchProvider provider)
    //{
    //    if (provider == null) return;
    //    await WatchProviderLauncher.LaunchAsync(_tmdbService, provider.ProviderId, 0, "");
    //}
}
