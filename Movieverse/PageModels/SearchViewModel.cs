using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;
using TMDbLib.Objects.Search;

namespace Movieverse.PageModels;

public partial class SearchViewModel : BasePageModel
{
    [ObservableProperty] private string _searchQuery;
    [ObservableProperty] private bool _isEmpty = true;
    [ObservableProperty] private bool _searchCompleted;
    [ObservableProperty]
    private bool isEntryFocused;

    public SearchViewModel(TmdbService tmdbService, StorageService storageService, IConnectivity connectivity,
        OClient oClient, ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
    }
    //protected List<MediaList> mediaLists = new();
    //public ObservableRangeCollection<MediaList> MovieListsToDisplay { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchedMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchedTvShows { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> SearchedPersons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchHistory { get; } = new();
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
        if (string.IsNullOrWhiteSpace(query))
            return;

        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            SearchQuery = query;
            await FillMediaLists();
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"PerformSearch query: {query}"));
        }
        finally
        {
            WeakReferenceMessenger.Default.Send(new DismissKeyboardMessage());
            IsBusy = false;
        }
    }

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
    }

    public void ResetSearch()
    {
        SearchQuery = string.Empty;
        IsEmpty = true;
        SearchCompleted = false;
        ResetLists();
    }

    protected override Task LoadData(bool isForceRefresh = false)
    {
        return Task.CompletedTask;
    }
}