using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class WatchlistPageModel : BasePageModel
{
    public WatchlistPageModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        WeakReferenceMessenger.Default.Register<WatchlistChangedMessage>(this, (r, m) =>
        {
            // Reset the flag so Appearing() will trigger a reload
            _dataLoaded = false;
            if(_isNavigatedTo)
                MainThread.BeginInvokeOnMainThread(async () => await LoadData());
        });

        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { "MoviesPage", MovieWatchlist },
            { "SeriesPage", TvShowWatchlist },
            { "SeasonsPage", SeasonWatchlist },
            { "EpisodesPage", EpisodeWatchlist },
			//{ nameof(Videos), Videos }
		};
    }

    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        WeakReferenceMessenger.Default.Unregister<WatchlistChangedMessage>(this);
    }

    [ObservableProperty] private bool _isRefreshing;

    public ObservableRangeCollection<WatchableVisualMedia> MovieWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TvShowWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SeasonWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> EpisodeWatchlist { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

    private IDisposable _listenerRegistration;
    public const string WatchlistMovie = "watchlist-movie";

    //public void StartListening()
    //{
    //    var uid = CrossFirebaseAuth.Current.CurrentUser?.Uid;
    //    if (string.IsNullOrEmpty(uid)) return;

    //    // 1. Point to the nested collection
    //    var query = CrossFirebaseFirestore.Current
    //        .GetCollection("users")
    //        .GetDocument(uid)
    //        .GetCollection(WatchlistMovie);

    //    // 2. Start the real-time snapshot listener
    //    _listenerRegistration = query.AddSnapshotListener<WatchableVisualMedia>((snapshot) =>
    //    {
    //        if (snapshot == null || snapshot.Documents == null) return;

    //        // 'doc' here is the IDocumentSnapshot<WatchableVisualMedia>
    //        var items = snapshot.Documents
    //            .Select(doc => doc.Data) // In some versions of Plugin.Firebase, .Data is used
    //            .ToList();

    //        // ALTERNATIVELY, if .Data doesn't work, use:
    //        // var items = snapshot.Documents.Select(doc => doc.ToObject<WatchableVisualMedia>()).ToList();

    //        MainThread.BeginInvokeOnMainThread(() =>
    //        {
    //            MovieWatchlist.Clear();
    //            foreach (var item in items)
    //            {
    //                MovieWatchlist.Add(item);
    //            }
    //        });
    //    });
    //}

    //// Always stop the listener when the ViewModel/Page is destroyed
    //public void Dispose()
    //{
    //    _listenerRegistration?.Dispose();
    //}

    protected override void ResetLists()
    {
        base.ResetLists();
        MovieWatchlist.Clear();
        TvShowWatchlist.Clear();
        SeasonWatchlist.Clear();
        EpisodeWatchlist.Clear();
        FavoritePeople.Clear();
    }

    protected override async Task LoadData()
    {
        await _storageService.Init();
        ResetLists();
        //await _storageService.Init();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "Movies",
            Container = MovieWatchlist,
            Page = "MoviesPage",
            Items = _storageService.GetWatchlist().ToList()
        });
        mediaLists.Add(new MediaList
        {
            Title = "TV Shows",
            Container = TvShowWatchlist,
            Page = "SeriesPage",
            Items = _storageService.GetWatchlist(MediaType.Tv).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //	Title = "Seasons",
        //	Container = SeasonWatchlist,
        //	Page = "SeasonsPage",
        //	Items = _storageService.GetWatchlist(MediaType.Season).ToList()
        //});
        mediaLists.Add(new MediaList
        {
            Title = "Episodes",
            Container = EpisodeWatchlist,
            Page = "EpisodesPage",
            Items = _storageService.GetWatchlist(MediaType.Episode).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //    Title = "Favorite People",
        //    Container = FavoritePeople,
        //    Items = _storageService.GetFavoritePersonList().ToList()
        //});
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }
}
