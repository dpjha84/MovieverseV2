using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Helpers;
using Movieverse.Models;
using System.Diagnostics;
using System.Globalization;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

[QueryProperty(nameof(Media), nameof(Media))]
public partial class MonkeyDetailsViewModel : DetailViewModel
{
    [ObservableProperty] private string _backdrop;
    [ObservableProperty] private string _image;
    [ObservableProperty] private Movie _media;
    [ObservableProperty] private string _originalLanguage;
    [ObservableProperty] private string _duration;
    [ObservableProperty] private string _genreText;
    [ObservableProperty] private string _imdbRating;
    [ObservableProperty] private int _watchProvidersCount;

    public MonkeyDetailsViewModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        IInAppReviewService reviewService,
        ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, reviewService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { "CastPage",        Casts        },
            { "CrewPage",        Crew         },
            { "ImagesPage",      Images       },
            { "RecommendedPage", Recommended  },
            { "SimilarPage",     SimilarMovies},
            { nameof(Videos),    Videos       }
        };
    }

    // -------------------------------------------------------------------------
    // Collections
    // -------------------------------------------------------------------------
    public ObservableRangeCollection<WatchableVisualMedia> Casts { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Crew { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Images { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Videos { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Recommended { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SimilarMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> GenreItems { get; } = new();

    // Replaces WatchProvidersCount-only approach with a full bindable collection
    // so the header can show logos + names and handle tap-to-launch
    public ObservableRangeCollection<WatchProvider> WatchProviders { get; } = new();

    // -------------------------------------------------------------------------
    // Overrides
    // -------------------------------------------------------------------------
    protected override WatchableVisualMedia CreateWatchableMedia() => new()
    {
        Id = Media.Id,
        Name = Media.Title,
        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), Media.PosterPath),
        MediaType = MediaType.Movie
    };

    protected override void ResetLists()
    {
        base.ResetLists();
        Casts.Clear();
        Crew.Clear();
        Images.Clear();
        Recommended.Clear();
        SimilarMovies.Clear();
        Videos.Clear();
        GenreItems.Clear();
        WatchProviders.Clear();
    }

    // -------------------------------------------------------------------------
    // LoadData — Phase 1: sync UI shown immediately, Phase 2: async work
    // -------------------------------------------------------------------------
    protected override async Task LoadData()
    {
        if (Media == null) return;

        // ------------------------------------------------------------------
        // PHASE 1 — all synchronous, no awaits.
        // Page is visible to the user after this block completes.
        // ------------------------------------------------------------------
        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), Media.PosterPath);
        Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), Media.BackdropPath);

        try
        {
            OriginalLanguage = string.IsNullOrWhiteSpace(Media.OriginalLanguage)
                ? "Unknown"
                : new CultureInfo(Media.OriginalLanguage).DisplayName;
        }
        catch { OriginalLanguage = Media.OriginalLanguage; }

        ReleaseDate = Media.ReleaseDate?.ToString("dd-MMM-yyyy") ?? "N/A";
        ReleaseYear = Media.ReleaseDate?.Year.ToString() ?? "";
        Duration = Media.Runtime.HasValue ? $"{Media.Runtime} min" : "";
        GenreText = Media.Genres != null
                        ? string.Join(", ", Media.Genres.Select(x => x.Name).Take(2))
                        : "";

        // All list data already lives in the Media object — no network calls needed
        ResetLists();
        var tempLists = new List<MediaList>();

        if (Media.Genres?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Discover",
                Container = GenreItems,
                Items = Media.Genres
                                 .Select(x => new WatchableVisualMedia { Id = x.Id, Name = x.Name })
                                 .ToList()
            });

        if (Media.Credits?.Cast?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Cast",
                Container = Casts,
                Page = "CastPage",
                Items = Media.Credits.Cast.ToMediaList()
            });

        if (Media.Credits?.Crew?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Crew",
                Container = Crew,
                Page = "CrewPage",
                Items = Media.Credits.Crew.ToMediaList()
            });

        if (Media.Images?.Posters?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Images",
                Container = Images,
                Page = "ImagesPage",
                Items = Media.Images.Posters
                                 .Take(12)
                                 .Select(x => new WatchableVisualMedia
                                 {
                                     Id = Media.Id,
                                     Image = AppConstants.GetImageSource(
                                                 AppConstants.GetImagePrefix(ImageType.Poster),
                                                 x.FilePath)
                                 })
                                 .ToList()
            });

        if (Media.Videos?.Results?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Videos",
                Container = Videos,
                Page = nameof(Videos),
                Items = Transformer.Instance.ToMediaList(Media.Videos.Results)
            });

        if (Media.Recommendations?.Results?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Recommended",
                Container = Recommended,
                Page = "RecommendedPage",
                Items = Media.Recommendations.Results.ToMediaList()
            });

        if (Media.Similar?.Results?.Any() == true)
            tempLists.Add(new MediaList
            {
                Title = "Similar",
                Container = SimilarMovies,
                Page = "SimilarPage",
                Items = Media.Similar.Results.ToMediaList()
            });

        // Single batched UI update — no loop, no Task.Delay
        MovieListsToDisplay.AddRange(tempLists);
        foreach (var list in tempLists.Where(l => l.Items != null))
            list.Container.AddRange(list.Items);

        // ------------------------------------------------------------------
        // PHASE 2 — async, fires after UI is already visible.
        // All three tasks run in parallel.
        // ------------------------------------------------------------------
        var watchlistTask = _storageService.InCollection(GetWatchlistCollection(MediaType.Movie), Media.Id);
        var historyTask = _storageService.InCollection(GetHistoryCollection(MediaType.Movie), Media.Id);
        var providersTask = _tmdbService.GetWatchProvidersAsync(Media.Id, isTvShow: false);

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

    // -------------------------------------------------------------------------
    // Commands
    // -------------------------------------------------------------------------

    /// <summary>
    /// Launches the streaming app if installed, otherwise opens Play Store.
    /// </summary>
    [RelayCommand]
    private async Task OpenProvider(WatchProvider provider)
    {
        if (provider == null) return;
        await WatchProviderLauncher.LaunchAsync(provider.ProviderId, Media?.Title);
    }

    [RelayCommand]
    private async Task GoToTmdb()
    {
        await Browser.Default.OpenAsync(
            $"https://www.themoviedb.org/movie/{Media.Id}",
            BrowserLaunchMode.SystemPreferred);
    }

    [RelayCommand]
    private async Task GoToImdb()
    {
        if (!string.IsNullOrWhiteSpace(Media.ImdbId))
            await Browser.Default.OpenAsync(
                $"https://www.imdb.com/title/{Media.ImdbId}",
                BrowserLaunchMode.SystemPreferred);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    private IEnumerable<WatchProviderItem> GetWatchProviders()
    {
        if (Media.WatchProviders?.Results == null)
            return Enumerable.Empty<WatchProviderItem>();

        Media.WatchProviders.Results.TryGetValue(_settingsService.RegionCode, out var wp);
        if (wp == null)
            return Enumerable.Empty<WatchProviderItem>();

        return (wp.FlatRate ?? Enumerable.Empty<WatchProviderItem>())
            .Concat(wp.Free ?? Enumerable.Empty<WatchProviderItem>())
            .Concat(wp.Buy ?? Enumerable.Empty<WatchProviderItem>())
            .Concat(wp.Rent ?? Enumerable.Empty<WatchProviderItem>())
            .Concat(wp.Ads ?? Enumerable.Empty<WatchProviderItem>())
            .DistinctBy(x => x.ProviderName);
    }
}