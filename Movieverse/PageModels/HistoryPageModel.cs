using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class HistoryPageModel : BasePageModel
{
    public HistoryPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, ISettingsService settingsService)
    : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        WeakReferenceMessenger.Default.Register<HistoryChangedMessage>(this, (r, m) =>
        {
            _dataLoaded = false; // Mark for reload on next Appearing
        });
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
    {
        { "MoviesPage", MovieHistory },
        { "SeriesPage", TvShowHistory },
		//{ "SeasonsPage", SeasonWatchlist },
		{ "EpisodesPage", EpisodeHistory },
		//{ nameof(Videos), Videos }
	};
    }
    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        WeakReferenceMessenger.Default.Unregister<HistoryChangedMessage>(this);
    }
    [ObservableProperty] private bool _isRefreshing;

    public ObservableRangeCollection<WatchableVisualMedia> MovieHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TvShowHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SeasonHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> EpisodeHistory { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

    protected override void ResetLists()
    {
        base.ResetLists();
        MovieHistory.Clear();
        TvShowHistory.Clear();
        SeasonHistory.Clear();
        EpisodeHistory.Clear();
        FavoritePeople.Clear();
    }

    protected override async Task LoadData()
    {
        await _storageService.Init();
        ResetLists();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "Movies",
            Container = MovieHistory,
            Page = "MoviesPage",
            Items = _storageService.GetHistorylist().ToList()
        });
        mediaLists.Add(new MediaList
        {
            Title = "TV Shows",
            Container = TvShowHistory,
            Page = "SeriesPage",
            Items = _storageService.GetHistorylist(MediaType.Tv).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //	Title = "Seasons",
        //	Container = SeasonHistory,
        //	Items = storageService.GetHistorylist(MediaType.Season).ToList()
        //});
        mediaLists.Add(new MediaList
        {
            Title = "Episodes",
            Container = EpisodeHistory,
            Page = "EpisodesPage",
            Items = _storageService.GetHistorylist(MediaType.Episode).ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //    Title = "Seasons",
        //    Container = FavoritePeople,
        //    Items = storageService.GetFavoritePersonList().ToList()
        //});
        //mediaLists.Add(new MediaList
        //{
        // Title = "Episodes",
        // Container = FavoritePeople,
        // Items = storageService.GetFavoritePersonList().ToList()
        //});
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }
}