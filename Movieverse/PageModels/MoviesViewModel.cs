using System.Collections.Generic;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using Movieverse.PageModels;
using Movieverse.ViewModels;

namespace Movieverse.PageModels;

public partial class MoviesViewModel : ObservableObject//BasePageModel
{
	private bool _dataLoaded;
	private bool _isNavigatedTo;
	private readonly TmdbService _tmdbService;
	[ObservableProperty]
	bool _isRefreshing;

    [ObservableProperty]
    bool _isBusy;

    public MoviesViewModel(TmdbService tmdbService)
	{
		_tmdbService = tmdbService;
	}
	//public MoviesViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService)
	//		: base(tmdbService, connectivity, oClient, storageService)
	//{
	//		pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
	//		{
	//				{ PageType.NowPlayingMoviesPage.ToString(), NowPlayingMovies },
	//				{ PageType.UpcomingMoviesPage.ToString(), UpcomingMovies },
	//				{ PageType.PopularMoviesPage.ToString(), PopularMovies },
	//				{ PageType.TopRatedMoviesPage.ToString(), TopRatedMovies },
	//				{ PageType.PopularPersonsPage.ToString(), PopularPersons },
	//				{ PageType.NetflixOriginalsPage.ToString(), NetflixOriginals },
	//				{ PageType.AmazonPrimeOriginalsPage.ToString(), AmazonPrimeOriginals },
	//				{ PageType.OnTheAir.ToString(), OnTheAir },
	//				{ PageType.Trending.ToString(), Trending },
	//				{ PageType.AiringToday.ToString(), AiringToday },
	//				{ PageType.Popular.ToString(), Popular },
	//				{ PageType.TopRated.ToString(), TopRated },
	//		};
	//}

	[RelayCommand]
	private async Task Appearing()
	{
        IsBusy = true;
        if (!_isNavigatedTo)
            await _tmdbService.Init();
		//await Refresh();
		LoadData();
        IsBusy = false;
    }

	[RelayCommand]
	private void Refresh()
	{
		try
		{
			if(IsRefreshing)
				return;

			IsRefreshing = true;
			IsBusy = true;
			LoadData();
		}
		catch (Exception e)
		{
			//_errorHandler.HandleError(e);
		}
		finally
		{
			IsRefreshing = false;
            IsBusy = false;
        }
	}
	protected List<MediaList> mediaLists = new();
	public ObservableRangeCollection<MediaList> MovieListsToDisplay { get; } = new();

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

	private void ResetLists()
	{
		//base.ResetLists();
		mediaLists.Clear();
		MovieListsToDisplay.Clear();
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
	[RelayCommand]
	private void NavigatedTo() =>
		   _isNavigatedTo = true;

	[RelayCommand]
	private void NavigatedFrom() =>
		_isNavigatedTo = false;
	private void LoadData()
	{
		var reg = Globals.Region;
		var lang = Globals.Language;
		ResetLists();

		//mediaLists.AddRange(MovieListsToDisplay);

		var discoverList = new List<WatchableVisualMedia> { new WatchableVisualMedia { Name = "Trailers" } };
		discoverList.AddRange(_tmdbService.Genres);

		mediaLists.Add(new MediaList
		{
			Title = "Trending movies",
			Page = nameof(PageType.TrendingMoviesPage),
			Container = TrendingMovies,
            Items = _tmdbService.TrendingMovies
            //Action = () => _tmdbService.GetTrendingAsync()
		});
		mediaLists.Add(new MediaList
		{
			Title = "discover",
			Container = DiscoverItems,
			Items = discoverList
		});

		mediaLists.Add(new MediaList
		{
			Title = "Now playing movies",
			Page = nameof(PageType.NowPlayingMoviesPage),
			Container = NowPlayingMovies,
			Items = _tmdbService.NowPlayingMovies,
			//Action = () => _tmdbService.GetNowPlayingMoviesAsync(),
			ExtraInfo1 = reg,
			ExtraInfo2 = lang == "All" ? "" : lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Upcoming movies",
			Page = nameof(PageType.UpcomingMoviesPage),
			Container = UpcomingMovies,
			//Action = () => _tmdbService.GetUpcomingMoviesAsync(),
			Items = _tmdbService.UpcomingMovies,
			ExtraInfo1 = reg,
			ExtraInfo2 = lang == "All" ? "" : lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Popular movies",
			Page = nameof(PageType.PopularMoviesPage),
			Container = PopularMovies,
			//Action = () => _tmdbService.GetPopularMoviesAsync()
			Items = _tmdbService.PopularMovies
		});
		mediaLists.Add(new MediaList
		{
			Title = "Top rated movies",
			Page = nameof(PageType.TopRatedMoviesPage),
			Container = TopRatedMovies,
			//Action = () => _tmdbService.GetTopRatedMoviesAsync()
			Items = _tmdbService.TopRatedMovies
		});
		mediaLists.Add(new MediaList
		{
			Title = "On The Air TV shows",
			Page = nameof(PageType.OnTheAir),
			Container = OnTheAir,
			//Action = () => _tmdbService.GetTvShowsOnTheAirAsync(),
			Items = _tmdbService.TvShowsOnTheAir,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Airing Today TV shows",
			Page = nameof(PageType.AiringToday),
			Container = AiringToday,
			//Action = () => _tmdbService.GetTvShowsAiringTodayAsync(),
			Items = _tmdbService.TvShowsAiringToday,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Netflix originals TV shows",
			Page = nameof(PageType.NetflixOriginalsPage),
			Container = NetflixOriginals,
			//Action = () => _tmdbService.GetNetflixOriginalsAsync(),
			Items = _tmdbService.NetflixOriginals,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Prime Originals TV shows",
			Page = nameof(PageType.AmazonPrimeOriginalsPage),
			//Action = () => _tmdbService.GetAmazonOriginalsAsync(),
			Items = _tmdbService.AmazonOriginals,
			Container = AmazonPrimeOriginals,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Popular TV shows",
			Page = nameof(PageType.Popular),
			//Action = () => _tmdbService.GetTvShowsPopularAsync(),
			Items = _tmdbService.PopularTvShows,
			Container = Popular,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Top Rated TV shows",
			Page = nameof(PageType.TopRated),
			//Action = () => _tmdbService.GetTvShowsTopRatedAsync(),
			Items = _tmdbService.TopRatedTvShows,
			Container = TopRated
		});
		mediaLists.Add(new MediaList
		{
			Title = "Popular people",
			Page = nameof(PageType.PopularPersonsPage),
			Container = PopularPersons,
			//Action = () => _tmdbService.GetPopularPeopleAsync()
			Items = _tmdbService.PopularPeople
		});

	//	var downloadTasks = mediaLists.Select(async x =>
	//{
	//	if (x.Items == null || !x.Items.Any())
	//		x.Items = await x.Action.Invoke();
	//}).ToList();

	//	while (downloadTasks.Any())
	//	{
	//		var finishedTask = await Task.WhenAny(downloadTasks);
	//		downloadTasks.Remove(finishedTask);
	//	}
		MovieListsToDisplay.AddRange(mediaLists);
		foreach (var list in MovieListsToDisplay)
			if (list.Items != null)
				list.Container.AddRange(list.Items);
	}

	private Task<IEnumerable<IMedia>> GetData(IEnumerable<IMedia> items)
    {
        return Task.FromResult<IEnumerable<IMedia>>(items.ToList());
    }

	private async Task LoadDataByPageRoute(MediaList list)
	{
		//IsBusy = true;
		try
		{
			//if (connectivity.NetworkAccess != NetworkAccess.Internet)
			//{
			//    await Shell.Current.DisplayAlert("No connectivity!", "Please check internet and try again.", "OK");
			//    return;
			//}
			switch (list.Page)
			{
				case nameof(PageType.TrendingMoviesPage):
					list.Container.AddRange(await _tmdbService.GetTrendingAsync(list.PageNumber));
					break;
				case nameof(PageType.NowPlayingMoviesPage):
					list.Container.AddRange(await _tmdbService.GetNowPlayingMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.UpcomingMoviesPage):
					list.Container.AddRange(await _tmdbService.GetUpcomingMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.PopularMoviesPage):
					list.Container.AddRange(await _tmdbService.GetPopularMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.TopRatedMoviesPage):
					list.Container.AddRange(await _tmdbService.GetTopRatedMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.PopularPersonsPage):
					list.Container.AddRange(await _tmdbService.GetPopularPeopleAsync(list.PageNumber));
					break;
					//case nameof(FavoritePeoplePage):
					//    list.Container.AddRange(await GetData(await tmdbService.GetFavoritePeople()));
					//    break;
			}
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Unable to get movies: {ex.Message}");
		}
		finally
		{
			//IsBusy = false;
		}
	}

    [RelayCommand]
    private async Task Search()
    {
        await Shell.Current.GoToAsync(nameof(TestPage));
    }

    //[RelayCommand]
    //private new async Task GoToDetails(WatchableVisualMedia monkey)
    //{
    //    await base.GoToDetails(monkey);
    //}

    [RelayCommand]
	private async Task LoadMore(string pageRoute)
	{
		//if (pageRoute == nameof(FavoritePeoplePage))
		// return;

		var list = mediaLists.FirstOrDefault(x => x.Page == pageRoute);
		if (list != null)
		{
			++list.PageNumber;
			await LoadDataByPageRoute(list);
		}
	}

}

public class DiscoverItem
{
	public string Title { get; set; }
}