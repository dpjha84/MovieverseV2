using System.Net.Http.Json;
using System.Text;
using Movieverse.Caching;
using Movieverse.Models;
using TMDbLib.Client;
using TMDbLib.Objects.Discover;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.Trending;
using TMDbLib.Objects.TvShows;
using MediaType = Movieverse.Models.MediaType;
using TSMovie = TMDbLib.Objects.Search.SearchMovie;
using Movie = TMDbLib.Objects.Movies.Movie;

namespace Movieverse.Services;

public class TmdbService
{
    public const string ApiKey = "967abbed236b6e3d97da4ced26b2199c";

    private readonly HttpClient _httpClient = new() { BaseAddress = new Uri("https://api.themoviedb.org") };
    private readonly OClient _oClient;
    private readonly bool _prefetch = true;
    private readonly TMDbClient _tClient;
    private readonly Func<TSMovie, bool> filterNoise;
    private readonly Func<WatchableVisualMedia, bool> filterNoiseMedia;
	private readonly Func<TSMovie, bool> filterUpcoming;

    public TmdbService(OClient oClient, TMDbClient tClient)
    {
        _oClient = oClient;
        _tClient = tClient;
        filterNoise = x => x.GenreIds?.Count > 0 && x is { PosterPath: not null, ReleaseDate: not null };
	}

    public List<WatchableVisualMedia> TrendingMovies { get; private set; }
    public List<WatchableVisualMedia> NowPlayingMovies { get; private set; }
    public List<WatchableVisualMedia> UpcomingMovies { get; private set; }
    public List<WatchableVisualMedia> NowPlayingMoviesTrailers { get; private set; }
    public List<WatchableVisualMedia> UpcomingMoviesTrailers { get; private set; }
    public List<WatchableVisualMedia> TopRatedMovies { get; private set; }
    public List<WatchableVisualMedia> PopularMovies { get; private set; }
    public List<WatchableVisualMedia> PopularPeople { get; private set; }
    public List<WatchableVisualMedia> TvShowsOnTheAir { get; private set; }
    public List<WatchableVisualMedia> TvShowsAiringToday { get; private set; }
    public List<WatchableVisualMedia> NetflixOriginals { get; private set; }
    public List<WatchableVisualMedia> AmazonOriginals { get; private set; }
    public List<WatchableVisualMedia> PopularTvShows { get; private set; }
    public List<WatchableVisualMedia> TopRatedTvShows { get; private set; }
    public List<WatchableVisualMedia> Genres { get; private set; }

    public async Task Init()
    {
        TrendingMovies = await GetTrendingAsync();        
        NowPlayingMovies = await GetNowPlayingMoviesAsync();
        UpcomingMovies = await GetUpcomingMoviesAsync();
        TopRatedMovies = await GetTopRatedMoviesAsync();
        PopularMovies = await GetPopularMoviesAsync();
        PopularPeople = await GetPopularPeopleAsync();
        TvShowsOnTheAir = await GetTvShowsOnTheAirAsync();
        TvShowsAiringToday  = await GetTvShowsOnTheAirAsync();
        NetflixOriginals = await GetNetflixOriginalsAsync();
        AmazonOriginals = await GetAmazonOriginalsAsync();
        PopularTvShows = await GetTvShowsPopularAsync();
        TopRatedTvShows = await GetTvShowsTopRatedAsync();
        Genres = await GetMovieGenresAsync();
    }
    public async Task InitTrailers()
    {
        NowPlayingMoviesTrailers = await GetNowPlayingTrailersAsync();
        UpcomingMoviesTrailers = await GetUpcomingTrailersAsync();
    }

    public async Task<List<WatchableVisualMedia>> GetTrendingAsync(int page = 1)
    {
	    try
	    {
		    var data = await CacheRepo.Default.GetOrCreateAsync($"trendingAll-{page}",
			    async () =>
			    {
				    var movies = await _tClient.GetTrendingAllAsync(TimeWindow.Day, page);
				    return Transformer.Instance.ToMediaList(movies.Results).ToList();
			    });
		    return data.Shuffle().Take(8).OrderByDescending(x=> x.TmdbRating).ToList();
	    }
	    catch (Exception ex)
	    {
		    return new List<WatchableVisualMedia>();
	    }
    }

    public async Task<List<WatchableVisualMedia>> GetNowPlayingMoviesAsync(int page = 1)
    {
        var key = Globals.Lang == null
            ? $"now_playing-{Globals.Reg}-all-{page}"
            : $"now_playing-{Globals.Reg}-{Globals.Lang}-{page}";

        return await CacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                SearchContainer<TSMovie> result;
                if(Globals.Lang == null)
                {
                    result = await _tClient.GetMovieNowPlayingListAsync(region: Globals.Reg, page: page);
                }
                else
                {
                    var movies = _tClient.DiscoverMoviesAsync();
                    movies.WhereReleaseDateIsInRegion(Globals.Reg);
                    movies.WhereOriginalLanguageIs(Globals.Lang);
                    var today = DateTime.UtcNow;
                    movies.WherePrimaryReleaseDateIsAfter(today.AddDays(-15));
                    movies.WherePrimaryReleaseDateIsBefore(today.AddDays(5));
                    movies.OrderBy(DiscoverMovieSortBy.PrimaryReleaseDateDesc);
                    result = await movies.Query(page);
                }
                var data = result.Results.Where(filterNoise).ToMediaList(true);
                return data;
            });
    }

    public async Task<List<WatchableVisualMedia>> GetNowPlayingTrailersAsync(int page = 1)
    {
	    var movies = await GetNowPlayingMoviesAsync(page);
		var trailers = new List<WatchableVisualMedia>();
		foreach (var movie in movies)
		{
			var movieDetails = await GetMovieAsync(movie.Id);
			if(movieDetails.Videos.Results.Any())
				trailers.Add(Transformer.Instance.ToMediaList(movieDetails.Videos.Results).FirstOrDefault());
		}
		return trailers;
	}
    public async Task<List<WatchableVisualMedia>> GetUpcomingTrailersAsync(int page = 1)
    {
	    var movies = await GetUpcomingMoviesAsync(page);
	    var trailers = new List<WatchableVisualMedia>();
	    foreach (var movie in movies)
	    {
		    var movieDetails = await GetMovieAsync(movie.Id);
		    if (movieDetails.Videos.Results.Any())
			    trailers.Add(Transformer.Instance.ToMediaList(movieDetails.Videos.Results).FirstOrDefault());
	    }
	    return trailers;
    }

	public async Task<List<WatchableVisualMedia>> GetUpcomingMoviesAsync(int page = 1)
    {
        var key = Globals.Lang == null
            ? $"upcoming-{Globals.Reg}-all-{page}"
            : $"upcoming-{Globals.Reg}-{Globals.Lang}-{page}";

        return await CacheRepo.Default.GetOrCreateAsync(key,
            async () =>
            {
                SearchContainer<TSMovie> result;
                if(Globals.Lang == null)
                {
                    result = await _tClient.GetMovieUpcomingListAsync(region: Globals.Reg, page: page);
                }
                else
                {
                    var movies = _tClient.DiscoverMoviesAsync();
                    if(Globals.Lang != null)
                        movies.WhereOriginalLanguageIs(Globals.Lang);
                    movies.WhereReleaseDateIsInRegion(Globals.Reg);
                    var today = DateTime.UtcNow;
                    movies.WherePrimaryReleaseDateIsAfter(today.AddDays(6));
                    movies.OrderBy(DiscoverMovieSortBy.PrimaryReleaseDate);
                    result = await movies.Query(page);
                }
                return result.Results.Where(filterNoise).ToMediaList(true);
            });
    }
    public async Task<List<WatchableVisualMedia>> GetMovieGenresAsync(int page = 1)
    {
        return await CacheRepo.Default.GetOrCreateAsync("movieGenres",
            async () =>
            {
                var genres = await _tClient.GetMovieGenresAsync();
                // convert genres to List<WatchableVisualMedia>
                return genres.Select(x => new WatchableVisualMedia
                {
                    Id = x.Id,
                    Name = x.Name,
                    MediaType = MediaType.Genre
                }).ToList();

            });
    }
    public async Task<List<WatchableVisualMedia>> GetTvGenresAsync(int page = 1)
    {
        return await CacheRepo.Default.GetOrCreateAsync("tvGenres",
            async () =>
            {
                var genres = await _tClient.GetTvGenresAsync();
                return genres.Select(x => new WatchableVisualMedia
                {
                    Id = x.Id,
                    Name = x.Name,
                    MediaType = MediaType.Genre
                }).ToList();
            });
    }

    public async Task<List<WatchableVisualMedia>> DiscoverMoviesAsync(int genreId, int startYear = 0, int endYear = 0, string lang = null, int page = 1)
    {
        return await CacheRepo.Default.GetOrCreateAsync($"discoverMovies-{genreId}-{startYear}-{endYear}-{lang}-{page}",
            async () =>
            {
                var movies = _tClient.DiscoverMoviesAsync();
                // convert startYear and endYear to DateTimes
                if(startYear != 0)
                    movies.WherePrimaryReleaseDateIsAfter(new DateTime(startYear, 1, 1));
                if(endYear != 0)
                    movies.WherePrimaryReleaseDateIsBefore(new DateTime(endYear, 12, 31));
                movies.IncludeWithAnyOfGenre(new List<int>{ genreId });
                if(lang != null)
                    movies.WhereOriginalLanguageIs(lang);
                movies.OrderBy(DiscoverMovieSortBy.PopularityDesc);
                var items = await movies.Query(page);
                return items.Results.ToMediaList();
            });
    }
    public async Task<List<WatchableVisualMedia>> DiscoverTvShowsAsync(int startYear, int endYear, int genreId, string lang, int page = 1)
    {
	    var tvs = _tClient.DiscoverTvShowsAsync();
	    tvs.WhereFirstAirDateIsAfter(new DateTime(startYear, 1, 1));
	    tvs.WhereFirstAirDateIsBefore(new DateTime(endYear, 12, 31));
	    tvs.WhereGenresInclude(new List<int> { genreId });
	    tvs.WhereOriginalLanguageIs(lang);
		tvs.OrderBy(DiscoverTvShowSortBy.PopularityDesc);
		var items = await tvs.Query(page);
	    return items.Results.ToMediaList();
    }

	public async Task<List<WatchableVisualMedia>> GetPopularMoviesAsync(int page = 1)
    {
        return await CacheRepo.Default.GetOrCreateAsync($"popularMovies-{page}",
            async () =>
            {
                var items = await _tClient.GetMoviePopularListAsync(Globals.Lang, page, Globals.Reg);
                return items.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetTopRatedMoviesAsync(int page = 1)
    {
        return await CacheRepo.Default.GetOrCreateAsync($"topRatedMovies-{page}",
            async () =>
            {
                var items = await _tClient.GetMovieTopRatedListAsync(Globals.Lang, page, Globals.Reg);
                return items.ToMediaList();
            });
    }

    public async Task<List<WatchableVisualMedia>> GetPopularPeopleAsync(int page = 1)
    {
        return await CacheRepo.Default.GetOrCreateAsync($"popularPeople-{page}",
            async () =>
            {
                var items = await _tClient.GetPersonPopularListAsync(page, Globals.Lang);
                if (items == null) return [];
                return items.ToMediaList();
            });
    }

    public async Task<Person> GetPersonAsync(int personId)
    {
        return await CacheRepo.PersonDetails.GetOrCreateAsync($"{personId}_personSummary", async () =>
            await _tClient.GetPersonAsync(personId,
                PersonMethods.Images
                | PersonMethods.MovieCredits
                | PersonMethods.TvCredits));
    }

    public async Task<Movie> GetMovieAsync(int movieId)
    {
        return await CacheRepo.MovieSummary.GetOrCreateAsync($"{movieId}_movieSummary", async () =>
            await _tClient.GetMovieAsync(movieId,
                MovieMethods.Credits
                | MovieMethods.Images
                | MovieMethods.Similar
                | MovieMethods.Videos
                | MovieMethods.Recommendations
                | MovieMethods.ExternalIds
                | MovieMethods.WatchProviders));
    }

    //public async Task<SeriesDetailPageMedia> GetSeriesAsync(int id)
    //{
    //    return await CacheRepo.SeriesSummary.GetOrCreateAsync($"{id}_seriesSummary",
    //        async () =>
    //        {
    //            var series = await _httpClient.GetFromJsonAsync<SeriesDetailResult>(
    //                $"{TmdbUrls.SeriesDetail(id)}&api_key={ApiKey}");
    //            var data = Transformer.Instance.ToMedia(series);
    //            return data;
    //        });
    //}

    public async Task<SearchContainer<SearchBase>> SearchMovies(string query, int page = 1)
    {
        var items = await _tClient.SearchMultiAsync(query, page);
        return items;
    }

    public async Task<TvSeason> GetSeason(int showId, int seasonNumber)
    {
	    return await CacheRepo.TvSeasonSummary.GetOrCreateAsync($"{showId}_tvSeasonSummary_{seasonNumber}", async () =>
	    {
		    var season = await _tClient.GetTvSeasonAsync(showId, seasonNumber, TvSeasonMethods.Credits
		                                                          | TvSeasonMethods.Images
		                                                          | TvSeasonMethods.Videos
		                                                          | TvSeasonMethods.Images);
			//season.SeriesId = showId;

			return season;
		});
    }

    public async Task<TvShow> GetTvShow(int mediaId)
    {
	    return await CacheRepo.TvShowSummary.GetOrCreateAsync($"{mediaId}_tvSeasonSummary", async () =>
	    {
			var tv = await _tClient.GetTvShowAsync(mediaId, TvShowMethods.Credits
			                                                | TvShowMethods.Recommendations
			                                                | TvShowMethods.Similar
			                                                | TvShowMethods.Videos
			                                                | TvShowMethods.WatchProviders | TvShowMethods.ExternalIds);

			tv.PosterPath = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), tv.PosterPath);
			tv.BackdropPath = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), tv.BackdropPath);
			return tv;
		});

		
    }

    public async Task<string> GetImdbRating(string imdbId)
    {
        if (string.IsNullOrWhiteSpace(imdbId)) return "";
        return await CacheRepo.MediaImdbRating.GetOrCreateAsync($"{imdbId}_imdbRating",
            async () =>
            {
                var item = _oClient.GetItem(imdbId);
                if (item != null && item.Ratings.Count > 0)
                {
                    var rating = item.Ratings?[0].Value.Replace("/10", "");
                    return rating;
                }
                return "";
            });
    }
    public async Task<List<WatchableVisualMedia>> GetNetflixOriginalsAsync(int page = 1)
    {
	    var key = Globals.Lang == null
		    ? $"netflix_originals-{Globals.Reg}-all-{page}"
		    : $"netflix_originals-{Globals.Reg}-{Globals.Lang}-{page}";

	    return await CacheRepo.Default.GetOrCreateAsync(key,
		    async () =>
		    {
				var tvs = _tClient.DiscoverTvShowsAsync();
				tvs.WhereOriginalLanguageIs(Globals.Lang);
				tvs.WhereNetworksInclude(new List<int> { 213 });
				tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
				var items = await tvs.Query(page);
                if (items == null) return [];
				return items.Results.ToMediaList();
			});
    }

    public async Task<List<WatchableVisualMedia>> GetAmazonOriginalsAsync(int page = 1)
    {
	    var key = Globals.Lang == null
		    ? $"prime_videos-{Globals.Reg}-all-{page}"
		    : $"prime_videos-{Globals.Reg}-{Globals.Lang}-{page}";

	    return await CacheRepo.Default.GetOrCreateAsync(key,
		    async () =>
		    {
				var tvs = _tClient.DiscoverTvShowsAsync();
				tvs.WhereOriginalLanguageIs(Globals.Lang);
				tvs.WhereNetworksInclude(new List<int> { 1024 });
				tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
				var items = await tvs.Query(page);
                if (items == null) return [];
				return items.Results.ToMediaList();
			});
    }

	public async Task<List<WatchableVisualMedia>> GetTvShowsAiringTodayAsync(int page = 1)
    {
	    var key = Globals.Lang == null
		    ? $"tv_airing_today-{Globals.Reg}-all-{page}"
		    : $"tv_airing_today-{Globals.Reg}-{Globals.Lang}-{page}";

	    return await CacheRepo.Default.GetOrCreateAsync(key,
		    async () =>
		    {
				var tvs = _tClient.DiscoverTvShowsAsync();
				tvs.WhereAirDateIsAfter(DateTime.Now);
				tvs.WhereAirDateIsBefore(DateTime.Now.AddDays(1));
				tvs.WhereOriginalLanguageIs(Globals.Lang);
				tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
				var items = await tvs.Query(page);
				return items.Results.ToMediaList();
			});
    }

    public async Task<List<WatchableVisualMedia>> GetTvShowsOnTheAirAsync(int page = 1)
    {
	    var key = Globals.Lang == null
		    ? $"tv_on_air-{Globals.Reg}-all-{page}"
		    : $"tv_on_air-{Globals.Reg}-{Globals.Lang}-{page}";

	    return await CacheRepo.Default.GetOrCreateAsync(key,
		    async () =>
		    {
				var tvs = _tClient.DiscoverTvShowsAsync();
				tvs.WhereAirDateIsAfter(DateTime.Now.Subtract(TimeSpan.FromHours(1)));
				tvs.WhereAirDateIsBefore(DateTime.Now.AddHours(1));
				tvs.WhereOriginalLanguageIs(Globals.Lang);
				tvs.OrderBy(DiscoverTvShowSortBy.PrimaryReleaseDateDesc);
				var items = await tvs.Query(page);
                if (items == null) return [];
				return items.Results.ToMediaList();
			});
	}
    public async Task<List<WatchableVisualMedia>> GetTvShowsPopularAsync(int page = 1)
    {
	    var key = Globals.Lang == null
		    ? $"tv_popular-{Globals.Reg}-all-{page}"
		    : $"tv_popular-{Globals.Reg}-{Globals.Lang}-{page}";

	    return await CacheRepo.Default.GetOrCreateAsync(key,
		    async () =>
		    {
				var tvs = _tClient.DiscoverTvShowsAsync();
				tvs.WhereOriginalLanguageIs(Globals.Lang);
				tvs.OrderBy(DiscoverTvShowSortBy.PopularityDesc);
				var items = await tvs.Query(page);
				return items.Results.ToMediaList();
			});
	}
    public async Task<List<WatchableVisualMedia>> GetTvShowsTopRatedAsync(int page = 1)
    {
	    var key = Globals.Lang == null
		    ? $"tv_top_rated-{Globals.Reg}-all-{page}"
		    : $"tv_top_rated-{Globals.Reg}-{Globals.Lang}-{page}";

	    return await CacheRepo.Default.GetOrCreateAsync(key,
		    async () =>
		    {
				var data = await _tClient.GetTvShowListAsync(TvShowListType.TopRated, page);
                if (data == null) return [];
				return data.Results.ToMediaList();
			});
	}

    public async Task<IEnumerable<WatchableVisualMedia>> GetTrailersAsync(int id)
    {
        return await CacheRepo.MovieVideos.GetOrCreateAsync($"{id}_movieTrailers",
            async () =>
            {
                var videosWrapper = await _httpClient.GetFromJsonAsync<VideosWrapper>(
                    $"{TmdbUrls.Trailers(id)}&api_key={ApiKey}");

                return new List<Video>().Select(x => new WatchableVisualMedia { Name = x.key, Image = x.Thumbnail });
            });
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetSeriesTrailersAsync(int id)
    {
        return await CacheRepo.SeriesVideos.GetOrCreateAsync($"{id}_seriesTrailers",
            async () =>
            {
                var videosWrapper = await _httpClient.GetFromJsonAsync<VideosWrapper>(
                    $"{TmdbUrls.SeriesTrailers(id)}&api_key={ApiKey}");

                return new List<Video>().Select(x => new WatchableVisualMedia { Name = x.key, Image = x.Thumbnail });
            });
    }

    public async Task<IEnumerable<WatchableVisualMedia>> GetCastImages(int personId)
    {
        return await CacheRepo.CastImages.GetOrCreateAsync($"{personId}_personImages", async () =>
        {
            var images = await _tClient.GetPersonImagesAsync(personId);

            var data = images.Profiles.ToMediaList();
            return data;
        });
    }
}