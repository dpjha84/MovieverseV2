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
    private CancellationTokenSource? _searchCancellation;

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
        {
            _searchCancellation?.Cancel();
            _searchCancellation = null;
            ResetLists();
            IsBusy = false;
            IsEmpty = true;
            return;
        }

        _searchCancellation?.Cancel();
        var searchCancellation = new CancellationTokenSource();
        _searchCancellation = searchCancellation;
        var cancellationToken = searchCancellation.Token;
        IsBusy = true;
        SearchQuery = query;
        ResetLists();
        IsEmpty = false;

        try
        {
            var data = await _tmdbService.SearchMovies(query, cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            FillMediaLists(data);
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"PerformSearch query: {query}"));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            if (ReferenceEquals(_searchCancellation, searchCancellation))
            {
                _searchCancellation = null;
                IsBusy = false;
                WeakReferenceMessenger.Default.Send(new DismissKeyboardMessage());
            }

            searchCancellation.Dispose();
        }
    }

    private void FillMediaLists(TMDbLib.Objects.General.SearchContainer<SearchBase> data)
    {
        IsEmpty = data.TotalResults == 0;
        if (IsEmpty)
            return;

        var mediaLists = new List<MediaList>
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
        _searchCancellation?.Cancel();
        _searchCancellation = null;
        SearchQuery = string.Empty;
        IsBusy = false;
        IsEmpty = true;
        SearchCompleted = false;
        ResetLists();
    }

    protected override Task LoadData(bool isForceRefresh = false)
    {
        return Task.CompletedTask;
    }
}