using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using TMDbLib.Objects.Discover;
using TMDbLib.Objects.Search;

namespace Movieverse.PageModels;

public partial class DiscoverSearchViewModel : BasePageModel
{
    // -----------------------------------------------------------------------
    // State flags
    // -----------------------------------------------------------------------

    /// <summary>True when the user has tapped the search bar (keyboard visible).</summary>
    [ObservableProperty] private bool _isSearchActive;

    /// <summary>True once the initial browse/trending data has been loaded.</summary>
    [ObservableProperty] private bool _hasLoadedInitialData;

    /// <summary>True when there is text in the search entry.</summary>
    [ObservableProperty] private bool _hasTypedText;

    /// <summary>True when no results exist for the current query/filter.</summary>
    [ObservableProperty] private bool _isEmpty = true;

    /// <summary>True while paginating (not the initial load).</summary>
    [ObservableProperty] private bool _isLoadingMore;

    /// <summary>True = Browse (Discover API), False = Trending.</summary>
    [ObservableProperty] private bool _isBrowseMode = true;

    /// <summary>True = Movies, False = TV Shows.</summary>
    [ObservableProperty] private bool _isMovieMode = true;

    // -----------------------------------------------------------------------
    // Filter state
    // -----------------------------------------------------------------------

    [ObservableProperty] private string? _selectedYear;
    [ObservableProperty] private LanguageOption? _selectedLanguage;
    [ObservableProperty] private SortOption? _activeSortOption;
    [ObservableProperty] private int _activeFilterCount;
    [ObservableProperty] private bool _hasActiveFilters;
    [ObservableProperty] private string _sectionTitle = "Popular Movies";

    // Filter strip only visible in Browse mode and when not actively searching
    public bool IsFilterStripVisible => IsBrowseMode && !IsSearchActive;

    // -----------------------------------------------------------------------
    // Collections
    // -----------------------------------------------------------------------

    public ObservableRangeCollection<WatchableVisualMedia> SearchHistory { get; } = new();
    public ObservableRangeCollection<GenreItem> Genres { get; } = new();
    public ObservableRangeCollection<SortOption> SortOptions { get; } = new();
    public List<string> Years { get; } = BuildYearList();
    public List<LanguageOption> Languages { get; } = BuildLanguageList();

    public ObservableRangeCollection<WatchableVisualMedia> SearchedMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> SearchedTvShows { get; } = new();

    public ObservableRangeCollection<WatchableVisualMedia> SearchedPersons { get; } = new();

    // -----------------------------------------------------------------------
    // Pagination
    // -----------------------------------------------------------------------

    private int _currentPage = 1;
    private int _totalPages = 1;
    private string _currentSearchQuery = string.Empty;

    // -----------------------------------------------------------------------
    // Constructor
    // -----------------------------------------------------------------------

    public DiscoverSearchViewModel(
        TmdbService tmdbService,
        StorageService storageService,
        IConnectivity connectivity,
        OClient oClient,
        ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        InitSortOptions();
    }

    // -----------------------------------------------------------------------
    // Partial property callbacks — react to filter changes immediately
    // -----------------------------------------------------------------------

    partial void OnIsBrowseModeChanged(bool value)
    {
        OnPropertyChanged(nameof(IsFilterStripVisible));
        SectionTitle = BuildSectionTitle();
        _ = RefreshDiscoverAsync();
    }

    partial void OnIsMovieModeChanged(bool value)
    {
        // Reload genres for the new content type
        _ = LoadGenresAsync();
        SectionTitle = BuildSectionTitle();
        _ = RefreshDiscoverAsync();
    }

    partial void OnSelectedYearChanged(string? value) => OnFilterChanged();
    partial void OnSelectedLanguageChanged(LanguageOption? value) => OnFilterChanged();
    partial void OnIsSearchActiveChanged(bool value) => OnPropertyChanged(nameof(IsFilterStripVisible));

    private void OnFilterChanged()
    {
        RecalcFilterCount();
        _ = RefreshDiscoverAsync();
    }

    // -----------------------------------------------------------------------
    // Commands
    // -----------------------------------------------------------------------

    [RelayCommand]
    private async Task LoadInitialData()
    {
        if (HasLoadedInitialData) return;
        HasLoadedInitialData = true;
        await LoadGenresAsync();
        await RefreshDiscoverAsync();
    }

    [RelayCommand]
    private void SetBrowseMode()
    {
        IsBrowseMode = true;
    }

    [RelayCommand]
    private void SetTrendingMode()
    {
        IsBrowseMode = false;
    }

    [RelayCommand]
    private void ToggleContentType(string type)
    {
        IsMovieMode = type == "Movie";
    }

    [RelayCommand]
    private void ToggleGenre(GenreItem genre)
    {
        genre.IsSelected = !genre.IsSelected;
        RecalcFilterCount();
        _ = RefreshDiscoverAsync();
    }

    [RelayCommand]
    private void SelectSort(SortOption option)
    {
        foreach (var s in SortOptions)
            s.IsSelected = false;
        option.IsSelected = true;
        ActiveSortOption = option;
        _ = RefreshDiscoverAsync();
    }

    [RelayCommand]
    private void ClearFilters()
    {
        foreach (var g in Genres) g.IsSelected = false;
        SelectedYear = null;
        SelectedLanguage = null;
        foreach (var s in SortOptions) s.IsSelected = false;
        SortOptions.FirstOrDefault(s => s.Key == "popularity.desc")!.IsSelected = true;
        ActiveSortOption = SortOptions.First(s => s.Key == "popularity.desc");
        RecalcFilterCount();
        _ = RefreshDiscoverAsync();
    }

    [RelayCommand]
    private async Task PerformSearch(string query)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            _currentSearchQuery = query;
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

    private async Task FillMediaLists()
    {
        if (string.IsNullOrWhiteSpace(_currentSearchQuery))
            return;

        ResetLists();
        var data = await _tmdbService.SearchMovies(_currentSearchQuery);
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

    [RelayCommand]
    private void CancelSearch()
    {
        _currentSearchQuery = string.Empty;
        IsEmpty = false;
    }

    [RelayCommand]
    private async Task LoadMore()
    {
        if (IsLoadingMore || _currentPage >= _totalPages || IsSearchActive) return;
        IsLoadingMore = true;
        try
        {
            _currentPage++;
            await FetchDiscoverPageAsync(_currentPage, append: true);
        }
        finally
        {
            IsLoadingMore = false;
        }
    }

    // -----------------------------------------------------------------------
    // Discover / Trending logic
    // -----------------------------------------------------------------------

    private async Task RefreshDiscoverAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            _currentPage = 1;
            MovieListsToDisplay.Clear();
            await FetchDiscoverPageAsync(1, append: false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task FetchDiscoverPageAsync(int page, bool append)
    {
        try
        {
            List<WatchableVisualMedia> results;

            if (IsBrowseMode)
                results = await FetchDiscoverResultsAsync(page);
            else
                results = await FetchTrendingResultsAsync(page);

            IsEmpty = !append && results.Count == 0;

            if (append)
                MovieListsToDisplay.Add(new MediaList { Container = SearchedMovies, Items = results});
            else
                MovieListsToDisplay.Replace(new MediaList { Container = SearchedMovies, Items = results });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DiscoverSearchVM] Fetch error: {ex.Message}");
        }
    }

    /// <summary>Calls the TMDB Discover endpoint with the current filter state.</summary>
    private async Task<List<WatchableVisualMedia>> FetchDiscoverResultsAsync(int page)
    {
        var selectedGenreIds = Genres
            .Where(g => g.IsSelected)
            .Select(g => g.Id)
            .ToList();

        var sortBy = ActiveSortOption?.Key ?? "popularity.desc";

        if (IsMovieMode)
        {
            // Build the discover query using TMDbLib's fluent API
            var query = _tmdbService.Client.DiscoverMoviesAsync();

            if (selectedGenreIds.Count > 0)
                query = query.IncludeWithAllOfGenre(selectedGenreIds);

            if (!string.IsNullOrWhiteSpace(SelectedYear) && int.TryParse(SelectedYear, out var year))
            {
                query = query.WherePrimaryReleaseDateIsAfter(new DateTime(year, 1, 1));
                query = query.WherePrimaryReleaseDateIsBefore(new DateTime(year, 12, 31));
            }

            if (SelectedLanguage != null && SelectedLanguage.Code != "all")
                query = query.WhereOriginalLanguageIs(SelectedLanguage.Code);

            query = sortBy switch
            {
                "popularity.desc"       => query.OrderBy(DiscoverMovieSortBy.Popularity),
                "vote_average.desc"     => query.OrderBy(DiscoverMovieSortBy.VoteAverage),
                "release_date.desc"     => query.OrderBy(DiscoverMovieSortBy.PrimaryReleaseDate),
                "revenue.desc"          => query.OrderBy(DiscoverMovieSortBy.Revenue),
                _                       => query.OrderBy(DiscoverMovieSortBy.Popularity)
            };

            var result = await query.Query(page);
            _totalPages = result.TotalPages;
            return result.ToMediaList();
        }
        else
        {
            // TV Discover
            var query = _tmdbService.Client.DiscoverTvShowsAsync();

            if (selectedGenreIds.Count > 0)
                query = query.WhereGenresInclude(selectedGenreIds);

            if (SelectedLanguage != null && SelectedLanguage.Code != "all")
                query = query.WhereOriginalLanguageIs(SelectedLanguage.Code);

            query = sortBy switch
            {
                "popularity.desc"       => query.OrderBy(DiscoverTvShowSortBy.Popularity),
                "vote_average.desc"     => query.OrderBy(DiscoverTvShowSortBy.VoteAverage),
                "release_date.desc"     => query.OrderBy(DiscoverTvShowSortBy.FirstAirDate),
                _                       => query.OrderBy(DiscoverTvShowSortBy.Popularity)
            };

            var result = await query.Query(page);
            _totalPages = result.TotalPages;
            return result.ToMediaList();
        }
    }

    /// <summary>Fetches trending content (week window) from TMDB.</summary>
    private async Task<List<WatchableVisualMedia>> FetchTrendingResultsAsync(int page)
    {
        //if (IsMovieMode)
        //{
            var result = await _tmdbService.GetTrendingAsync(page: page);
            _totalPages = result.Count;
            return result;
        //}
        //else
        //{
        //    var result = await _tmdbService.TrendingTvShows(page);
        //    _totalPages = result.TotalPages;
        //    return result.Results.OfType<SearchBase>().ToMediaList();
        //}
    }

    // -----------------------------------------------------------------------
    // Genre loading
    // -----------------------------------------------------------------------

    private async Task LoadGenresAsync()
    {
        try
        {
            Genres.Clear();
            if (IsMovieMode)
            {
                var movieGenres = await _tmdbService.GetMovieGenresAsync();
                Genres.AddRange(movieGenres.Select(g => new GenreItem { Id = g.Id, Name = g.Name }));
            }
            else
            {
                var tvGenres = await _tmdbService.GetTvGenresAsync();
                Genres.AddRange(tvGenres.Select(g => new GenreItem { Id = g.Id, Name = g.Name }));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DiscoverSearchVM] Genre load error: {ex.Message}");
        }
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private void InitSortOptions()
    {
        SortOptions.AddRange(new[]
        {
            new SortOption { Key = "popularity.desc",   DisplayName = "Popular",    IsSelected = true },
            new SortOption { Key = "vote_average.desc", DisplayName = "Top Rated"                     },
            new SortOption { Key = "release_date.desc", DisplayName = "Newest"                        },
            new SortOption { Key = "revenue.desc",      DisplayName = "Box Office"                    },
        });
        ActiveSortOption = SortOptions[0];
    }

    private void RecalcFilterCount()
    {
        int count = 0;
        count += Genres.Count(g => g.IsSelected);
        if (!string.IsNullOrWhiteSpace(SelectedYear)) count++;
        if (SelectedLanguage != null && SelectedLanguage.Code != "all") count++;
        ActiveFilterCount = count;
        HasActiveFilters = count > 0;
    }

    private string BuildSectionTitle()
    {
        var type = IsMovieMode ? "Movies" : "TV Shows";
        return IsBrowseMode ? $"Browse {type}" : $"Trending {type}";
    }

    private static List<string> BuildYearList()
    {
        var years = new List<string> { "Any year" };
        for (int y = DateTime.Now.Year; y >= 1970; y--)
            years.Add(y.ToString());
        return years;
    }

    private static List<LanguageOption> BuildLanguageList() => new()
    {
        new LanguageOption { Code = "all",  DisplayName = "Any Language" },
        new LanguageOption { Code = "en",   DisplayName = "English"      },
        new LanguageOption { Code = "hi",   DisplayName = "Hindi"        },
        new LanguageOption { Code = "es",   DisplayName = "Spanish"      },
        new LanguageOption { Code = "fr",   DisplayName = "French"       },
        new LanguageOption { Code = "de",   DisplayName = "German"       },
        new LanguageOption { Code = "ja",   DisplayName = "Japanese"     },
        new LanguageOption { Code = "ko",   DisplayName = "Korean"       },
        new LanguageOption { Code = "zh",   DisplayName = "Chinese"      },
        new LanguageOption { Code = "pt",   DisplayName = "Portuguese"   },
        new LanguageOption { Code = "it",   DisplayName = "Italian"      },
    };

    protected override Task LoadData(bool isForceRefresh = false) => Task.CompletedTask;
}
