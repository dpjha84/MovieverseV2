using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class WatchlistPageModel : BasePageModel
{
	public WatchlistPageModel(
		TmdbService tmdbService,
		IConnectivity connectivity,
		OClient oClient,
		StorageService storageService)
		: base(tmdbService, connectivity, oClient, storageService)
	{
		pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
		{
			{ "MoviesPage", MovieWatchlist },
			{ "SeriesPage", TvShowWatchlist },
			{ "SeasonsPage", SeasonWatchlist },
			{ "EpisodesPage", EpisodeWatchlist },
			//{ nameof(Videos), Videos }
		};
	}

	[ObservableProperty] private bool _isRefreshing;

	public ObservableRangeCollection<WatchableVisualMedia> MovieWatchlist { get; } = new();
	public ObservableRangeCollection<WatchableVisualMedia> TvShowWatchlist { get; } = new();
	public ObservableRangeCollection<WatchableVisualMedia> SeasonWatchlist { get; } = new();
	public ObservableRangeCollection<WatchableVisualMedia> EpisodeWatchlist { get; } = new();
	public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

	protected override void ResetLists()
	{
		base.ResetLists();
		MovieWatchlist.Clear();
		TvShowWatchlist.Clear();
		SeasonWatchlist.Clear();
		EpisodeWatchlist.Clear();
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
        //      {
        //          Title = "Favorite People",
        //          Container = FavoritePeople,
        //          Items = storageService.GetFavoritePersonList().ToList()
        //      });
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }
}
