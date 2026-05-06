using CommunityToolkit.Mvvm.ComponentModel;
using Movieverse.Models;

namespace Movieverse.PageModels;

[QueryProperty(nameof(PageParams), nameof(PageParams))]
public partial class SeasonDetailsPageModel : DetailViewModel
{
    //public ObservableCollection<ReviewResult> Reviews { get; } = new();
    //private readonly StorageService _storageService;

    //private int _castPage = 1;
    //[ObservableProperty] private bool _containsTrailer;
    //[ObservableProperty] private string _historyIconSource = "history";
    //[ObservableProperty] private TvSeason _media;
    [ObservableProperty] private PageParams _pageParams;
    //private int _similarPage = 1;
    //[ObservableProperty] private string _watchlistIconSource = "bookmark";
    [ObservableProperty] private string _releaseYear;
    [ObservableProperty] private string _releaseDate;
    [ObservableProperty] private string _image;

    public SeasonDetailsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, IInAppReviewService reviewService, ISettingsService settingsService) : base(tmdbService, connectivity, oClient, storageService, reviewService, settingsService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { nameof(Casts), Casts },
            { nameof(Videos), Videos },
            { nameof(Episodes), Episodes }
        };
    }

    public ObservableRangeCollection<WatchableVisualMedia> Casts { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Videos { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> Episodes { get; } = new();

    protected override void ResetLists()
    {
        base.ResetLists();
        Casts.Clear();
        Videos.Clear();
        Episodes.Clear();
    }

    protected override WatchableVisualMedia CreateWatchableMedia()
    {
        return new WatchableVisualMedia
        {
            Id = PageParams.SeriesId,
            SeriesName = PageParams.SeriesName,
            //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), PageParams.SeriesBackdrop),
            Name = PageParams.Season.Name,
            SeasonNumber = PageParams.Season.SeasonNumber,
            MediaType = MediaType.Season,
            //Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), PageParams.Season.PosterPath)
            Image = MediaMapper.Img(ImageType.Poster, PageParams.Season.PosterPath),
            Backdrop = MediaMapper.Backdrop(PageParams.SeriesBackdrop, highRes: true)  // original
        };
    }

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        var Media = PageParams.Season;
        ReleaseYear = Media.AirDate.HasValue ? Media.AirDate.Value.Year.ToString() : "";
        ReleaseDate = Media.AirDate.HasValue ? Media.AirDate.Value.ToString("dd-MMM-yyyy") : "";

        Image = MediaMapper.Img(ImageType.Poster, Media.PosterPath);
        Backdrop = MediaMapper.Backdrop(PageParams.SeriesBackdrop, highRes: true);  // original

        //Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), Media.PosterPath);
        //Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), PageParams.SeriesBackdrop);
        //WatchlistIconSource = _storageService.InCollection(GetWatchlistCollection(MediaType.Season), Media.Id).GetAwaiter().GetResult()
        //    ? "bookmark_filled"
        //    : "bookmark";
        //HistoryIconSource = _storageService.InCollection(GetHistoryCollection(MediaType.Season), Media.Id).GetAwaiter().GetResult()
        //    ? "history_filled"
        //    : "history";

        ResetLists();
        var mediaLists = new List<MediaList>();
        mediaLists.Add(new MediaList
        {
            Title = "Cast",
            Container = Casts,
            Page = nameof(Casts),
            Items = Media.Credits.Cast.ToMediaList().ToList()
        });
        //mediaLists.Add(new MediaList
        //{
        //    Title = "Videos",
        //    Container = Videos,
        //    Page = nameof(Videos),
        //    Items = Transformer.Instance.ToMediaList(Media.Videos.Results)
        //}); //new() { Title = "Seasons", Page = "Seasons", SyncFetch = true, SyncItems = Media.Seasons},
        mediaLists.Add(new MediaList
        {
            Title = "Episodes",
            Container = Episodes,
            Page = nameof(Episodes),
            Items = Media.Episodes.ToMediaList(PageParams.SeriesId, PageParams.SeriesName, Media).ToList()
        });
        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in mediaLists.Where(l => l.Items != null))
            list.Container.AddRange(list.Items);
    }
}