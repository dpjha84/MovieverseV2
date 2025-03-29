using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class HistoryPageModel: BasePageModel
{
	public HistoryPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
		StorageService storageService)
	: base(tmdbService, connectivity, oClient, storageService)
{
	pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
	{
		{ "MoviesPage", MovieHistory },
		{ "SeriesPage", TvShowHistory },
		//{ "SeasonsPage", SeasonWatchlist },
		{ "EpisodesPage", EpisodeHistory },
		//{ nameof(Videos), Videos }
	};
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

    private void NavigatedTo() =>
           _isNavigatedTo = true;

    [RelayCommand]
    private void NavigatedFrom() =>
        _isNavigatedTo = false;

    [RelayCommand]
    private void Appearing()
    {
        IsBusy = true;
        //if (!_isNavigatedTo)
        //    await _tmdbService.Init();
        //await Refresh();
        LoadData();
        IsBusy = false;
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

    private void LoadData()
    {
        ResetLists();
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