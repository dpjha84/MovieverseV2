using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Helpers;
using Movieverse.Models;
using System.Diagnostics;
using System.Globalization;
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
    //[ObservableProperty] private string _imdbRating;

    public SeriesDetailsViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, IInAppReviewService reviewService, ISettingsService settingsService,
        IReleaseReminderService releaseReminderService, ReleaseReminderAnalytics releaseReminderAnalytics)
        : base(tmdbService, connectivity, oClient, storageService, reviewService, settingsService,
            releaseReminderService, releaseReminderAnalytics)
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
            Image = MediaMapper.Img(Media.PosterPath),
            Backdrop = MediaMapper.Backdrop(Media.BackdropPath, highRes: true)  // original
        };
    }

    public ObservableRangeCollection<WatchableVisualMedia> Casts { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Videos { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> Recommended { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> Similar { get; } = new();

    //public ObservableCollection<ReviewResult> Reviews { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Seasons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> GenreItems { get; } = new();
    public ObservableRangeCollection<WatchProvider1> WatchProviders { get; } = new();

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        // ── Phase 1 — instant, synchronous, no network ─────────────────
        OriginalLanguage = string.IsNullOrWhiteSpace(Media.OriginalLanguage)
            ? Media.OriginalLanguage
            : new CultureInfo(Media.OriginalLanguage).DisplayName;

        ReleaseYear = Media.FirstAirDate.HasValue
            ? Media.FirstAirDate.Value.Year.ToString() : "";
        ReleaseDate = Media.FirstAirDate.HasValue
            ? Media.FirstAirDate.Value.ToString("dd-MMM-yyyy") : "";
        await LoadReleaseReminderStatusAsync(Media.FirstAirDate, MediaType.Tv);
        GenreText = string.Join(", ", Media.Genres?.Select(x => x.Name).Take(2) ?? Enumerable.Empty<string>());

        ResetLists();

        // ── Phase 2 — heavy mapping offloaded to background ────────────
        var mediaLists = await Task.Run(() =>
        {
            var lists = new List<MediaList>();

            if (Media.Genres?.Count > 0)
                lists.Add(new MediaList
                {
                    Title = "Genres",
                    Container = GenreItems,
                    Items = Media.Genres
                        .Select(x => new WatchableVisualMedia { Id = x.Id, Name = x.Name })
                        .ToList()
                });

            if (Media.Credits?.Cast?.Count > 0)
                lists.Add(new MediaList
                {
                    Title = "Cast",
                    Page = nameof(Casts),
                    Container = Casts,
                    Items = Media.Credits.Cast.ToMediaList().ToList()
                });

            if (Media.Seasons?.Count > 0)
                lists.Add(new MediaList
                {
                    Title = "Seasons",
                    Container = Seasons,
                    Page = nameof(Seasons),
                    Items = Media.Seasons.ToMediaList(Media.Id, Media.BackdropPath).ToList()
                });

            if (Media.Videos?.Results?.Count > 0)
                lists.Add(new MediaList
                {
                    Title = "Videos",
                    Container = Videos,
                    Page = nameof(Videos),
                    Items = Transformer.Instance.ToMediaList(Media.Videos.Results)
                });

            if (Media.Recommendations?.Results?.Count > 0)
                lists.Add(new MediaList
                {
                    Title = "Recommended",
                    Container = Recommended,
                    Page = nameof(Recommended),
                    Items = Media.Recommendations.Results.ToMediaList()
                });

            if (Media.Similar?.Results?.Count > 0)
                lists.Add(new MediaList
                {
                    Title = "Similar",
                    Container = Similar,
                    Page = nameof(Similar),
                    Items = Media.Similar.ToMediaList()
                });

            return lists;
        });

        // ── Phase 3 — UI update on main thread ─────────────────────────
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in mediaLists.Where(l => l.Items != null))
            list.Container.AddRange(list.Items);

        var watchlistTask = _storageService.InCollection(GetWatchlistCollection(MediaType.Tv), Media.Id);
        var historyTask = _storageService.InCollection(GetHistoryCollection(MediaType.Tv), Media.Id);
        var providersTask = _tmdbService.GetWatchProvidersAsync(Media.Id, isTvShow: true);
        //var imdbRatingTask = _tmdbService.GetImdbRating(Media.ExternalIds?.ImdbId);

        await Task.WhenAll(watchlistTask, historyTask, providersTask);

        WatchlistIconSource = watchlistTask.Result ? "bookmark_filled" : "bookmark";
        HistoryIconSource = historyTask.Result ? "history_filled" : "history";
        //ImdbRating = imdbRatingTask.Result;

        var providers = providersTask.Result.Where(p => WatchProviderLauncher.IsSupported(p.ProviderId)).ToList();
        if (providers?.Any() == true)
        {
            Debug.WriteLine($"First provider: {providers[0].ProviderName} - {providers[0].LogoUrl}");
            WatchProviders.AddRange(providers);
            WatchProvidersCount = providers.Count;
        }

        // IMDb loads separately — doesn't block the rest of Phase 2
        _ = LoadImdbRatingAsync(Media.ExternalIds?.ImdbId);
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
        WatchProviders.Clear();
    }

    [RelayCommand]
    private async Task GoToTmdb()
    {
        await Browser.Default.OpenAsync(
            $"https://www.themoviedb.org/tv/{Media.Id}",
            BrowserLaunchMode.SystemPreferred);
    }

    [RelayCommand]
    private async Task GoToImdb()
    {
        if (!string.IsNullOrWhiteSpace(Media.ExternalIds?.ImdbId))
            await Browser.Default.OpenAsync(
                $"https://www.imdb.com/title/{Media.ExternalIds?.ImdbId}",
                BrowserLaunchMode.SystemPreferred);
    }
}