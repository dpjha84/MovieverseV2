using System.Collections.Generic;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Caching;
using Movieverse.Models;
using Movieverse.PageModels;

namespace Movieverse.PageModels;

public partial class MediaHandler
{
    private readonly TmdbService tmdbService;
    private readonly IConnectivity connectivity;
    private readonly OClient oClient;
    private readonly StorageService _storageService;

    public MediaHandler(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService)
    {
        this.tmdbService = tmdbService;
        this.connectivity = connectivity;
        this.oClient = oClient;
        _storageService = storageService;
    }
    [RelayCommand]
    public async Task GoToDetails(WatchableVisualMedia monkey)
    {
        //if (IsBusy || monkey == null || monkey.Id == 0 || monkey.Name == null)
        //    return;
        //IsBusy = true;
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Theme: {Application.Current?.RequestedTheme}, Goto page: {monkey.MediaType} - {monkey.Name}"));
        var sw = Stopwatch.StartNew();
		try
		{
			if (this is SearchViewModel) StorageService.AddToSearchHistory(monkey);

			//        if (CrossMauiMTAdmob.Current.IsInterstitialLoaded() && _storageService.ShouldShowAd())
			//        {
			//         CrossMauiMTAdmob.Current.ShowInterstitial();
			//CrossMauiMTAdmob.Current.OnInterstitialOpened += (sender, args) => _storageService.SetLastAdShownTime();
			//        }

			switch (monkey.MediaType)
			{
				case MediaType.Movie:
					{
						var media = await tmdbService.GetMovieAsync(monkey.Id);
						await Shell.Current.GoToAsync(nameof(DetailsPage), true, new Dictionary<string, object>
					{
						{ nameof(Media), media }
					});
						break;
						//}
						//            case MediaType.Tv:
						//            {
						//                //var media = await tmdbService.GetSeriesSummary(monkey.Id);
						//                var media = await tmdbService.GetTvShow(monkey.Id);

						//                await Shell.Current.GoToAsync(nameof(SeriesDetailsPage), true, new Dictionary<string, object>
						//                {
						//                    { nameof(Media), media }
						//                });
						//                break;
						//            }
						//            case MediaType.Season:
						//            {
						//                //var media = await tmdbService.GetSeriesSummary(monkey.Id);
						//                var season = await tmdbService.GetSeason(monkey.Id, monkey.SeasonNumber);

						//                await Shell.Current.GoToAsync(nameof(SeasonDetailsPage), true, new Dictionary<string, object>
						//                {
						//                    {
						//                     nameof(PageParams), new PageParams
						//                     {
						//                      Season = season,
						//                      SeriesId = monkey.Id,
						//                      SeriesName = monkey.Name,
						//				SeriesBackdrop = monkey.Backdrop
						//                     }
						//                    }
						//	});
						//                break;
						//            }
						//            case MediaType.Episode:
						//            {
						//             //var media = await tmdbService.GetSeriesSummary(monkey.Id);
						//             var season = await tmdbService.GetSeason(monkey.SeriesId, monkey.SeasonNumber);
						//             //var ep = int.Parse(monkey.Name.Split(' ')[1]);

						//	await Shell.Current.GoToAsync(nameof(EpisodeDetailsPage), true, new Dictionary<string, object>
						//             {
						//              { nameof(EpPageParams), new EpPageParams {SeriesId = monkey.SeriesId, SeriesName = monkey.SeriesName, SeasonPosterPath = season.PosterPath, Episode = season.Episodes?.FirstOrDefault(x => x.EpisodeNumber == monkey.EpisodeNumber)} }
						//             });
						//             break;
						//            }
						//case MediaType.People:
						//                await Shell.Current.GoToAsync(nameof(CastDetailsPage), true, new Dictionary<string, object>
						//                {
						//                    { "Person", await tmdbService.GetPersonAsync(monkey.Id) }
						//                });
						//                break;
						//default:
						//              Console.WriteLine("Media type not known");
						//              break;
					}
			}
		}
		catch (Exception ex)
		{
			SentryHelper.SendException(ex);
			await Shell.Current.DisplayAlert("Something went wrong!", "Please try to open the app again.", "OK");
		}
		finally
		{
			//ToastHelper.Show($"GotoDetails time: {sw.ElapsedMilliseconds} ms");
			//IsBusy = false;
		}
    }
}

public partial class MoviesViewModel : BasePageModel
{
	public MoviesViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService)
			: base(tmdbService, connectivity, oClient, storageService)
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

    protected override void ResetLists()
    {
        base.ResetLists();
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
	private async Task Appearing()
	{
        if (LocalCache.Instance.Get("welcomePageSeen") != "true")
        {
            await Shell.Current.GoToAsync(nameof(WelcomePage), true);
            return;
        }
        IsBusy = true;
		try
		{
            if (!_dataLoaded)
            {
                await tmdbService.Init();
                _dataLoaded = true;
                LoadData();
            }
            // This means we are being navigated to
            else if (!_isNavigatedTo)
            {
				if (Globals.MainPageReloadRequired)
				{
                    await tmdbService.Init();
                    LoadData();
					Globals.MainPageReloadRequired = false;

                }
            }
        }
		finally
		{
            IsBusy = false;
        }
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

		var discoverList = new List<WatchableVisualMedia> { new WatchableVisualMedia { Name = "Trailers" } };
		discoverList.AddRange(tmdbService.Genres);

		mediaLists.Add(new MediaList
		{
			Title = "Trending movies",
			Page = nameof(PageType.TrendingMoviesPage),
			Container = TrendingMovies,
            Items = tmdbService.TrendingMovies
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
			Items = tmdbService.NowPlayingMovies,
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
			Items = tmdbService.UpcomingMovies,
			ExtraInfo1 = reg,
			ExtraInfo2 = lang == "All" ? "" : lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Popular movies",
			Page = nameof(PageType.PopularMoviesPage),
			Container = PopularMovies,
			//Action = () => _tmdbService.GetPopularMoviesAsync()
			Items = tmdbService.PopularMovies
		});
		mediaLists.Add(new MediaList
		{
			Title = "Top rated movies",
			Page = nameof(PageType.TopRatedMoviesPage),
			Container = TopRatedMovies,
			//Action = () => _tmdbService.GetTopRatedMoviesAsync()
			Items = tmdbService.TopRatedMovies
		});
		mediaLists.Add(new MediaList
		{
			Title = "On The Air TV shows",
			Page = nameof(PageType.OnTheAir),
			Container = OnTheAir,
			//Action = () => _tmdbService.GetTvShowsOnTheAirAsync(),
			Items = tmdbService.TvShowsOnTheAir,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Airing Today TV shows",
			Page = nameof(PageType.AiringToday),
			Container = AiringToday,
			//Action = () => _tmdbService.GetTvShowsAiringTodayAsync(),
			Items = tmdbService.TvShowsAiringToday,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Netflix originals TV shows",
			Page = nameof(PageType.NetflixOriginalsPage),
			Container = NetflixOriginals,
			//Action = () => _tmdbService.GetNetflixOriginalsAsync(),
			Items = tmdbService.NetflixOriginals,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Prime Originals TV shows",
			Page = nameof(PageType.AmazonPrimeOriginalsPage),
			//Action = () => _tmdbService.GetAmazonOriginalsAsync(),
			Items = tmdbService.AmazonOriginals,
			Container = AmazonPrimeOriginals,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Popular TV shows",
			Page = nameof(PageType.Popular),
			//Action = () => _tmdbService.GetTvShowsPopularAsync(),
			Items = tmdbService.PopularTvShows,
			Container = Popular,
			ExtraInfo1 = lang
		});
		mediaLists.Add(new MediaList
		{
			Title = "Top Rated TV shows",
			Page = nameof(PageType.TopRated),
			//Action = () => _tmdbService.GetTvShowsTopRatedAsync(),
			Items = tmdbService.TopRatedTvShows,
			Container = TopRated
		});
		mediaLists.Add(new MediaList
		{
			Title = "Popular people",
			Page = nameof(PageType.PopularPersonsPage),
			Container = PopularPersons,
			//Action = () => _tmdbService.GetPopularPeopleAsync()
			Items = tmdbService.PopularPeople
		});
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
					list.Container.AddRange(await tmdbService.GetTrendingAsync(list.PageNumber));
					break;
				case nameof(PageType.NowPlayingMoviesPage):
					list.Container.AddRange(await tmdbService.GetNowPlayingMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.UpcomingMoviesPage):
					list.Container.AddRange(await tmdbService.GetUpcomingMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.PopularMoviesPage):
					list.Container.AddRange(await tmdbService.GetPopularMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.TopRatedMoviesPage):
					list.Container.AddRange(await tmdbService.GetTopRatedMoviesAsync(list.PageNumber));
					break;
				case nameof(PageType.PopularPersonsPage):
					list.Container.AddRange(await tmdbService.GetPopularPeopleAsync(list.PageNumber));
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
        await Shell.Current.GoToAsync(nameof(SearchPage));
    }

	//[RelayCommand]
	//private async Task GoToDetails(WatchableVisualMedia monkey)
	//{
 //       await handler.GoToDetails(monkey);
 //   }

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