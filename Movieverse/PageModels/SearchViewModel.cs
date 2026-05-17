using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using TMDbLib.Objects.Search;

namespace Movieverse.PageModels;

public partial class SearchViewModel : BasePageModel
{
    // private readonly int _searchedMoviesPage = 1;
    // private readonly int _searchedPersonsPage = 1;
    // private readonly int _searchedTvShowsPage = 1;
    //private readonly StorageService _storageService;

    //private readonly _tmdbService __tmdbService;
    //private IEnumerable<MovieList> _movieLists;
    [ObservableProperty] private string _searchQuery;
    [ObservableProperty] private bool _isEmpty = true;

    public SearchViewModel(TmdbService tmdbService, StorageService storageService, IConnectivity connectivity,
        OClient oClient, ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        //__tmdbService = _tmdbService;
        //_storageService = storageService;
        //SearchHistory.AddRange(_storageService.GetSearchHistory());
    }
    //protected List<MediaList> mediaLists = new();
    //public ObservableRangeCollection<MediaList> MovieListsToDisplay { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchedMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchedTvShows { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> SearchedPersons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchHistory { get; } = new();

    //protected override async Task FillMediaLists()
    //{
    //    if (string.IsNullOrWhiteSpace(SearchQuery))
    //    {
    //        await base.FillMediaLists();
    //        return;
    //    }

    //    var data = await __tmdbService.SearchMovies(SearchQuery);
    //    var m = data.Results.OfType<SearchMovie>();
    //    mediaLists = new List<MediaList>
    //    {
    //        new()
    //        {
    //            Title = "Movies",
    //            Items = data.Results.OfType<SearchMovie>().ToMediaList(),
    //            Container = SearchedMovies
    //        },
    //        new()
    //        {
    //            Title = "TV Shows",
    //            Items = data.Results.OfType<SearchTv>().ToMediaList(),
    //            Container = SearchedTvShows
    //        },
    //        new()
    //        {
    //            Title = "People",
    //            Items = data.Results.OfType<SearchPerson>().ToMediaList(),
    //            Container = SearchedPersons
    //        }
    //    };
    //    await base.FillMediaLists();
    //}

    protected override void ResetLists()
    {
        base.ResetLists();
        MovieListsToDisplay.Clear();
        SearchedMovies.Clear();
        SearchedTvShows.Clear();
        SearchedPersons.Clear();
    }

    [RelayCommand]
    private async Task PerformSearch(string query)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            SearchQuery = query;
            await FillMediaLists();
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"PerformSearch query: {query}"));
            //MainThread.BeginInvokeOnMainThread(async () =>
            //{
            //    await FillMediaLists();
            //    SentryHelper.Send(() => SentrySdk.CaptureMessage($"PerformSearch query: {query}"));
            //});
        }
        finally
        {
            IsBusy = false;
        }
    }

    //[RelayCommand]
    //private async Task Back()
    //{
    //    await Shell.Current.GoToAsync("..", true);
    //}

    private async Task FillMediaLists()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
            return;

        ResetLists();
        var data = await _tmdbService.SearchMovies(SearchQuery);
        IsEmpty = data.TotalResults == 0;
        if (IsEmpty)
            return;

        var m = data.Results.OfType<SearchMovie>();
        var mediaLists = new List<MediaList>();
        mediaLists = new List<MediaList>
        {
            new()
            {
                Title = "Movies",
                Items = data.Results.OfType<SearchMovie>().ToMediaList(),
                Container = SearchedMovies
            },
            new()
            {
                Title = "TV Shows",
                Items = data.Results.OfType<SearchTv>().ToMediaList(),
                Container = SearchedTvShows
            },
            new()
            {
                Title = "People",
                Items = data.Results.OfType<SearchPerson>().ToMediaList(),
                Container = SearchedPersons
            }
        };

        MovieListsToDisplay.AddRange(mediaLists);
        foreach (var list in MovieListsToDisplay)
            if (list.Items != null)
                list.Container.AddRange(list.Items);
        //await base.FillMediaLists();
    }

    protected override Task LoadData(bool isForceRefresh = false)
    {
        return Task.CompletedTask;
    }
}