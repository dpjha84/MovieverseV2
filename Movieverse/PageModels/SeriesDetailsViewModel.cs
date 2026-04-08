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
            Image = MediaMapper.Img(ImageType.Poster, Media.PosterPath),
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
    public ObservableRangeCollection<WatchProvider> WatchProviders { get; } = new();

    protected override async Task LoadData()
    {
        OriginalLanguage = string.IsNullOrWhiteSpace(Media.OriginalLanguage)
            ? Media.OriginalLanguage
            : new CultureInfo(Media.OriginalLanguage).DisplayName;
        //ImdbRating = await _tmdbService.GetImdbRating(Media.ImdbId);
        
        //Image = MediaMapper.Img(ImageType.Poster, Media.PosterPath);
        //Backdrop = MediaMapper.Backdrop(Media.BackdropPath, highRes: true);  // original

        //TvShowId = Media.Id;
        //Series = Transformer.Instance.ToWatchableVisualMedia(Media);
        //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), Media.BackdropPath);
        ReleaseYear = Media.FirstAirDate.HasValue ? Media.FirstAirDate.Value.Year.ToString() : "";
        ReleaseDate = Media.FirstAirDate.HasValue ? Media.FirstAirDate.Value.ToString("dd-MMM-yyyy") : "";

        GenreText = string.Join(", ", Media.Genres.Select(x => x.Name).Take(2));
        //WatchProvidersCount = GetWatchProvidersCount();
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

    //private async Task LoadImdbRatingAsync()
    //{
    //    try
    //    {
    //        var rating = await _tmdbService.GetImdbRating(Media.ExternalIds?.ImdbId).ConfigureAwait(false);
    //        MainThread.BeginInvokeOnMainThread(() => ImdbRating = rating);
    //    }
    //    catch { }
    //}

    //[RelayCommand]
    //private async Task OpenProvider(WatchProvider provider)
    //{
    //    if (provider == null) return;
    //    IsBusy = true;
    //    try
    //    {
    //        await WatchProviderLauncher.LaunchAsync(_tmdbService, provider.ProviderId, Media.Id, Media?.Name);
    //    }
    //    finally
    //    {
    //        IsBusy = false;
    //    }
    //}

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

    //private int GetWatchProvidersCount()
    //{
    //    WatchProviders? wp = null;
    //    Media.WatchProviders?.Results?.TryGetValue(_settingsService.RegionCode, out wp);
    //    if (wp == null) return 0;

    //    wp.FlatRate ??= [];
    //    wp.Ads ??= [];
    //    wp.Buy ??= [];
    //    wp.Rent ??= [];
    //    wp.Free ??= [];

    //    var list = wp.FlatRate
    //        .Concat(wp.Free)
    //        .Concat(wp.Buy)
    //        .Concat(wp.Rent)
    //        .Concat(wp.Ads);

    //    return list.Select(x => x.ProviderName).Distinct().Count();
    //}
}