using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;
using System.Diagnostics;

namespace Movieverse.PageModels;

public partial class MoviesViewModel : BasePageModel
{
    public MoviesViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService, ISettingsService settingsService)
            : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { PageType.NowPlayingMoviesPage.ToString(), NowPlayingMovies },
            { PageType.UpcomingMoviesPage.ToString(), UpcomingMovies },
            { PageType.PopularMoviesPage.ToString(), PopularMovies },
            { PageType.TopRatedMoviesPage.ToString(), TopRatedMovies },
            { PageType.PopularPersonsPage.ToString(), PopularPersons },
            { PageType.NetflixOriginalsPage.ToString(), NetflixOriginals },
            { PageType.AmazonPrimeOriginalsPage.ToString(), AmazonPrimeOriginals },
            { PageType.OnTheAir.ToString(), OnTheAir },
            { PageType.Trending.ToString(), Trending },
            { PageType.AiringToday.ToString(), AiringToday },
            { PageType.Popular.ToString(), Popular },
            { PageType.TopRated.ToString(), TopRated },
        };
    }
    //public override void NavigatedFrom()
    //{
    //    base.NavigatedFrom();
    //    WeakReferenceMessenger.Default.Unregister<MainPageChangedMessage>(this);
    //}

    // Collections
    public ObservableRangeCollection<WatchableVisualMedia> NowPlayingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TrendingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> UpcomingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PopularMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TopRatedMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PopularPersons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> NetflixOriginals { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> AmazonPrimeOriginals { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> OnTheAir { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Trending { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> AiringToday { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Popular { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TopRated { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> DiscoverItems { get; } = new();

    protected override void ResetLists()
    {
        base.ResetLists(); // Clears MovieListsToDisplay in BasePageModel
        TrendingMovies.Clear();
        NowPlayingMovies.Clear();
        UpcomingMovies.Clear();
        PopularMovies.Clear();
        TopRatedMovies.Clear();
        PopularPersons.Clear();
        OnTheAir.Clear();
        AiringToday.Clear();
        NetflixOriginals.Clear();
        AmazonPrimeOriginals.Clear();
        Popular.Clear();
        TopRated.Clear();
        DiscoverItems.Clear();
    }

    protected override async Task LoadData()
    {
        await _tmdbService.Init();
        // 1. Prepare data off-thread
        //await _settingsService?.Initialization;
        var reg = _settingsService.Region;
        var lang = _settingsService.Language;

        // 2. Clear UI Collections
        ResetLists();

        var discoverList = new List<WatchableVisualMedia> { new WatchableVisualMedia { Name = "Trailers" } };
        if (_tmdbService.Genres != null)
            discoverList.AddRange(_tmdbService.Genres);

        // 3. Use a local list to prevent multiple UI notifications
        var internalMediaLists = new List<MediaList>();

        internalMediaLists.Add(new MediaList { Title = "Trending movies", Page = nameof(PageType.TrendingMoviesPage), Container = TrendingMovies, Items = _tmdbService.TrendingMovies });
        internalMediaLists.Add(new MediaList { Title = "discover", Container = DiscoverItems, Items = discoverList });
        internalMediaLists.Add(new MediaList { Title = "Now playing movies", Page = nameof(PageType.NowPlayingMoviesPage), Container = NowPlayingMovies, Items = _tmdbService.NowPlayingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang });
        internalMediaLists.Add(new MediaList { Title = "Upcoming movies", Page = nameof(PageType.UpcomingMoviesPage), Container = UpcomingMovies, Items = _tmdbService.UpcomingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang });
        internalMediaLists.Add(new MediaList { Title = "Popular movies", Page = nameof(PageType.PopularMoviesPage), Container = PopularMovies, Items = _tmdbService.PopularMovies });
        internalMediaLists.Add(new MediaList { Title = "Top rated movies", Page = nameof(PageType.TopRatedMoviesPage), Container = TopRatedMovies, Items = _tmdbService.TopRatedMovies });
        internalMediaLists.Add(new MediaList { Title = "On The Air TV shows", Page = nameof(PageType.OnTheAir), Container = OnTheAir, Items = _tmdbService.TvShowsOnTheAir, ExtraInfo1 = lang });
        internalMediaLists.Add(new MediaList { Title = "Airing Today TV shows", Page = nameof(PageType.AiringToday), Container = AiringToday, Items = _tmdbService.TvShowsAiringToday, ExtraInfo1 = lang });
        internalMediaLists.Add(new MediaList { Title = "Netflix originals TV shows", Page = nameof(PageType.NetflixOriginalsPage), Container = NetflixOriginals, Items = _tmdbService.NetflixOriginals, ExtraInfo1 = lang });
        internalMediaLists.Add(new MediaList { Title = "Prime Originals TV shows", Page = nameof(PageType.AmazonPrimeOriginalsPage), Container = AmazonPrimeOriginals, Items = _tmdbService.AmazonOriginals, ExtraInfo1 = lang });
        internalMediaLists.Add(new MediaList { Title = "Popular TV shows", Page = nameof(PageType.Popular), Container = Popular, Items = _tmdbService.PopularTvShows, ExtraInfo1 = lang });
        internalMediaLists.Add(new MediaList { Title = "Top Rated TV shows", Page = nameof(PageType.TopRated), Container = TopRated, Items = _tmdbService.TopRatedTvShows });
        internalMediaLists.Add(new MediaList { Title = "Popular people", Page = nameof(PageType.PopularPersonsPage), Container = PopularPersons, Items = _tmdbService.PopularPeople });

        // 4. Batch update UI
        //MovieListsToDisplay.AddRange(internalMediaLists);

        foreach (var list in internalMediaLists)
        {
            MovieListsToDisplay.Add(list);
            if (list.Items != null)
                list.Container.AddRange(list.Items);
            await Task.Yield();
            await Task.Delay(50);
        }
    }

    [RelayCommand]
    private async Task Search()
    {
        await Shell.Current.GoToAsync(nameof(SearchPage));
    }
}
