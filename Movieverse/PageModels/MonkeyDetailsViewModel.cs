using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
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
    [ObservableProperty] private string _releaseDate;
    [ObservableProperty] private string _duration;
    [ObservableProperty] private string _genreText;
    [ObservableProperty] private string _releaseYear;
	[ObservableProperty] private string _imdbRating;
    [ObservableProperty] private int _watchProvidersCount;

    public MonkeyDetailsViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService)
		: base(tmdbService, connectivity, oClient, storageService)
    {
		pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
		{
			{ "CastPage", Casts },
            { "CrewPage", Crew },
            { "ImagesPage", Images },
			{ "RecommendedPage", Recommended },
			{ "SimilarPage", SimilarMovies },
			{ nameof(Videos), Videos }
		};
	}

    protected override WatchableVisualMedia CreateWatchableMedia()
    {
        return new WatchableVisualMedia
        {
            Id = Media.Id,
            Name = Media.Title,
            Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), Media.PosterPath)
        };
    }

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
	}

	public ObservableRangeCollection<WatchableVisualMedia> Casts { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Crew { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Images { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Videos { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Recommended { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SimilarMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> GenreItems { get; } = new();

    [RelayCommand]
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
            //if (IsRefreshing)
            //    return;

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

    public void LoadData()
    {
		OriginalLanguage = string.IsNullOrWhiteSpace(Media.OriginalLanguage)
		    ? Media.OriginalLanguage
		    : new CultureInfo(Media.OriginalLanguage).DisplayName;
	    ReleaseDate = Media.ReleaseDate.HasValue ? Media.ReleaseDate.Value.ToString("dd-MMM-yyyy") : "";
	    ReleaseYear = Media.ReleaseDate.HasValue ? Media.ReleaseDate.Value.Year.ToString() : "";

		Duration = Media.Runtime.HasValue ? $"{Media.Runtime} min" : "";
        GenreText = string.Join(", ", Media.Genres.Select(x => x.Name));

	    Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), Media.PosterPath);
	    Backdrop = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Backdrop), Media.BackdropPath);
	    //ImdbRating = await tmdbService.GetImdbRating(Media.ImdbId);
		var providers = GetWatchProviders();
		WatchProvidersCount = providers.Count();
		//try
		//   {
		//    ImdbRating = await tmdbService.GetImdbRating(Media.ImdbId);
		//    var providers = GetWatchProviders();
		//    WatchProvidersCount = providers.Count();
		//    var linkParser = new Regex(@"\b(?:https?://|www\.)\S+\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
		//    var rawString = await Http.GetAsync($"https://www.themoviedb.org/movie/{Media.Id}/watch");

		//    foreach (Match m in linkParser.Matches(rawString))
		//	    if (m.Value.StartsWith("https://click.justwatch.com"))
		//	    {
		//		    WatchProviderLink = m.Value;
		//		    WatchProviderImage = $"https://media.themoviedb.org/t/p/original/{providers.FirstOrDefault()?.LogoPath}";
		//		    break;
		//	    };
		//}
		//   catch
		//   {
		//    // ignored
		//   }


		WatchlistIconSource = _storageService.IsWatchlist(Media.Id, MediaType.Movie)
		    ? "bookmark_filled"
		    : "bookmark";
	    HistoryIconSource = _storageService.IsHistory(Media.Id, MediaType.Movie)
            ? "history_filled"
            : "history";
		//await tmdbService.LoadMovieDetailData(Media);

		ResetLists();
        mediaLists.Add(new MediaList
		{
			Title = "discover",
			Container = GenreItems,
			Items = Media.Genres.Select(x => new WatchableVisualMedia { Id = x.Id, Name = x.Name }).ToList()
		});
		mediaLists.Add(new MediaList
	    {
		    Title = "Cast",
		    Container = Casts,
		    Page = "CastPage",
		    Items = Media.Credits.Cast.ToMediaList()
	    });
        mediaLists.Add(new MediaList
        {
            Title = "Crew",
            Container = Crew,
            Page = "CrewPage",
            Items = Media.Credits.Crew.ToMediaList()
        });
        mediaLists.Add(new MediaList
	    {
		    Title = "Images",
		    Container = Images,
		    Page = "ImagesPage",
		    Items = Media.Images.Posters.Select(x => new WatchableVisualMedia
			    {
				    Id = Media.Id, Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), x.FilePath)
			    })
			    .ToList()
	    });
	    mediaLists.Add(new MediaList
	    {
		    Title = "Videos",
		    Container = Videos,
		    Page = nameof(Videos),
		    Items = Transformer.Instance.ToMediaList(Media.Videos.Results)
	    });
	    mediaLists.Add(new MediaList
	    {
		    Title = "Recommended",
		    Container = Recommended,
		    Page = "RecommendedPage",
		    Items = Media.Recommendations.Results.ToMediaList()
	    });
	    mediaLists.Add(new MediaList
	    {
		    Title = "Similar",
		    Container = SimilarMovies,
		    Page = "SimilarPage",
		    Items = Media.Similar.Results.ToMediaList()
	    });
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
    }

    //protected WatchableVisualMedia CreateWatchableMedia()
    //{
	   // return new WatchableVisualMedia
	   // {
		  //  Id = Media.Id,
		  //  Name = Media.Title,
		  //  Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), Media.PosterPath)
	   // };
    //}

    public class WatchProviderData
		{
	    public string Name { get; set; }
	    public string LogoPath { get; set; }
			public string Link { get; set; }
		}

	private IEnumerable<WatchProviderItem> GetWatchProviders()
    {
	    WatchProviders? wp = null;
		Media.WatchProviders?.Results?.TryGetValue(Globals.Reg, out wp);
		if(wp == null) return [];

		wp.FlatRate ??= [];
	    wp.Ads ??= [];
	    wp.Buy ??= [];
	    wp.Rent ??= [];
	    wp.Free ??= [];

		var list =  wp.FlatRate
			.Concat(wp.Free)
			.Concat(wp.Buy)
			.Concat(wp.Rent)
			.Concat(wp.Ads);

		//return unique providers
		return list.DistinctBy(x => x.ProviderName);
	}
}