using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using System.Collections.ObjectModel;
using System.Text.Json;
using TMDbLib.Objects.Search;

namespace Movieverse.PageModels;

public partial class FavoriteSearchResult : ObservableObject
{
    public WatchableVisualMedia Media { get; init; }
    [ObservableProperty] private bool _isSelected;
}

public partial class FavoritesPageModel : ObservableObject
{
    private readonly TmdbService _tmdbService;
    private readonly ISettingsService _settingsService;
    private static readonly JsonSerializerOptions FavoriteJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private string _selectedFavoriteCategory = "Movie";
    private bool _hasLoadedSuggestions;

    [ObservableProperty] private string _favoriteSearchQuery;
    [ObservableProperty] private string _favoriteSearchMessage = "Search is optional. Choose from the picks above or find more.";
    [ObservableProperty] private bool _isSearchingFavorites;
    [ObservableProperty] private bool _isLoadingSuggestions;
    [ObservableProperty] private bool _isOnboarding;

    public ObservableCollection<FavoriteSearchResult> TopMoviePicks { get; } = new();
    public ObservableCollection<FavoriteSearchResult> TopTvPicks { get; } = new();
    public ObservableCollection<FavoriteSearchResult> PopularPeoplePicks { get; } = new();
    public ObservableCollection<FavoriteSearchResult> FavoriteCandidates { get; } = new();
    public ObservableRangeCollection<FavoritePreference> FavoritePicks { get; } = new();
    public bool HasTopMoviePicks => TopMoviePicks.Count > 0;
    public bool HasTopTvPicks => TopTvPicks.Count > 0;
    public bool HasPopularPeoplePicks => PopularPeoplePicks.Count > 0;
    public bool HasFavoriteCandidates => FavoriteCandidates.Count > 0;
    public bool HasFavoritePicks => FavoritePicks.Count > 0;
    public bool ShowFavoriteSearchResults => HasFavoriteCandidates && !IsSearchingFavorites;
    public bool IsMovieCategorySelected => _selectedFavoriteCategory == "Movie";
    public bool IsTvCategorySelected => _selectedFavoriteCategory == "TV";
    public bool IsActorCategorySelected => _selectedFavoriteCategory == "Actor";
    public int SelectedFavoriteCount => FavoritePicks
        .Where(favorite => favorite.Id > 0)
        .Select(favorite => (favorite.Id, favorite.MediaType))
        .Distinct()
        .Count();
    public bool CanComplete => !IsOnboarding || SelectedFavoriteCount >= 3;
    public string CompletionButtonText => IsOnboarding ? "Continue" : "Done";
    public string SelectionGuidance => IsOnboarding
        ? $"Choose at least 3 titles to personalize your feed ({Math.Min(SelectedFavoriteCount, 3)}/3 selected)."
        : "Choose movies, shows to personalize your recommendations.";
    public string FavoritePicksSummary => SelectedFavoriteCount == 0
        ? "No titles selected yet"
        : $"{SelectedFavoriteCount} title{(SelectedFavoriteCount == 1 ? "" : "s")} selected";

    public FavoritesPageModel(TmdbService tmdbService, ISettingsService settingsService)
    {
        _tmdbService = tmdbService;
        _settingsService = settingsService;
        FavoritePicks.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(FavoritePicksSummary));
            OnPropertyChanged(nameof(HasFavoritePicks));
            OnPropertyChanged(nameof(SelectedFavoriteCount));
            OnPropertyChanged(nameof(CanComplete));
            OnPropertyChanged(nameof(SelectionGuidance));
        };
        TopMoviePicks.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasTopMoviePicks));
        TopTvPicks.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasTopTvPicks));
        PopularPeoplePicks.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasPopularPeoplePicks));
        FavoriteCandidates.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasFavoriteCandidates));
            OnPropertyChanged(nameof(ShowFavoriteSearchResults));
        };
    }

    partial void OnIsSearchingFavoritesChanged(bool value) =>
        OnPropertyChanged(nameof(ShowFavoriteSearchResults));

    partial void OnIsOnboardingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanComplete));
        OnPropertyChanged(nameof(CompletionButtonText));
        OnPropertyChanged(nameof(SelectionGuidance));
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await _settingsService.Initialization;
        LoadFavoritePicks();
        SyncSelectionState();

        if (_hasLoadedSuggestions)
            return;

        IsLoadingSuggestions = true;
        try
        {
            var loaded = await Task.WhenAll(
                LoadSuggestionsAsync(() => _tmdbService.GetTopRatedMoviesAsync(), TopMoviePicks),
                LoadSuggestionsAsync(() => _tmdbService.GetTvShowsTopRatedAsync(), TopTvPicks)
                //LoadSuggestionsAsync(() => _tmdbService.GetPopularPeopleAsync(), PopularPeoplePicks)
                );

            _hasLoadedSuggestions = loaded.All(success => success);
            if (!loaded.All(success => success))
                FavoriteSearchMessage = "Some top picks couldn’t load. Search is still available.";
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            FavoriteSearchMessage = "Top picks couldn’t load. You can still search for favorites.";
        }
        finally
        {
            IsLoadingSuggestions = false;
        }
    }

    [RelayCommand]
    private void SelectFavoriteCategory(string category)
    {
        if (category is not ("Movie" or "TV" or "Actor"))
            return;

        _selectedFavoriteCategory = category;
        OnPropertyChanged(nameof(IsMovieCategorySelected));
        OnPropertyChanged(nameof(IsTvCategorySelected));
        OnPropertyChanged(nameof(IsActorCategorySelected));
        FavoriteCandidates.Clear();
        FavoriteSearchMessage = $"Search for a {category.ToLowerInvariant()} to add it.";
    }

    [RelayCommand]
    private async Task SearchFavorites()
    {
        var query = FavoriteSearchQuery?.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            FavoriteCandidates.Clear();
            FavoriteSearchMessage = "Enter a title or person to search.";
            return;
        }

        var searchCategory = _selectedFavoriteCategory;
        FavoriteCandidates.Clear();
        FavoriteSearchMessage = $"Searching {searchCategory.ToLowerInvariant()}s…";
        IsSearchingFavorites = true;
        try
        {
            var results = await _tmdbService.SearchMovies(query);
            if (_selectedFavoriteCategory != searchCategory)
                return;

            IEnumerable<WatchableVisualMedia> matches = searchCategory switch
            {
                "TV" => results.Results.OfType<SearchTv>().ToMediaList(),
                "Actor" => results.Results.OfType<SearchPerson>().ToMediaList(),
                _ => results.Results.OfType<SearchMovie>().ToMediaList()
            };

            foreach (var result in matches.Take(8))
            {
                FavoriteCandidates.Add(new FavoriteSearchResult
                {
                    Media = result,
                    IsSelected = IsFavoriteSelected(result)
                });
            }

            FavoriteSearchMessage = FavoriteCandidates.Count == 0
                ? $"No {searchCategory.ToLowerInvariant()} results found."
                : "Tap a result to add or remove it.";
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            FavoriteSearchMessage = "Search couldn’t load. Check your connection and try again.";
        }
        finally
        {
            IsSearchingFavorites = false;
        }
    }

    [RelayCommand]
    private void ToggleFavoritePick(FavoriteSearchResult candidate)
    {
        if (candidate?.Media == null)
            return;

        var item = candidate.Media;
        var existing = FavoritePicks.FirstOrDefault(favorite =>
            favorite.Id == item.Id && favorite.MediaType == item.MediaType);
        if (existing != null)
        {
            FavoritePicks.Remove(existing);
        }
        else
        {
            FavoritePicks.Add(new FavoritePreference
            {
                Id = item.Id,
                MediaType = item.MediaType,
                Name = item.Name,
                Image = item.Image,
                GenreIds = item.GenreIds?.ToList() ?? new List<int>()
            });
        }

        SaveFavoritePicks();
        SyncSelectionState();
    }

    [RelayCommand]
    private void RemoveFavoritePick(FavoritePreference item)
    {
        if (item == null)
            return;

        FavoritePicks.Remove(item);
        SaveFavoritePicks();
        SyncSelectionState();
    }

    private void LoadFavoritePicks()
    {
        FavoritePicks.Clear();
        try
        {
            var saved = JsonSerializer.Deserialize<List<FavoritePreference>>(
                _settingsService.FavoritePicksJson,
                FavoriteJsonOptions);
            foreach (var favorite in saved ?? new List<FavoritePreference>())
                FavoritePicks.Add(favorite);
        }
        catch (JsonException ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            _settingsService.FavoritePicksJson = "[]";
        }
        OnPropertyChanged(nameof(FavoritePicksSummary));
    }

    private async Task<bool> LoadSuggestionsAsync(
        Func<Task<List<WatchableVisualMedia>>> fetch,
        ObservableCollection<FavoriteSearchResult> destination)
    {
        try
        {
            var suggestions = await fetch();
            AddSuggestions(destination, suggestions);
            return true;
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            return false;
        }
    }

    private void AddSuggestions(
        ObservableCollection<FavoriteSearchResult> destination,
        IEnumerable<WatchableVisualMedia> suggestions)
    {
        destination.Clear();
        foreach (var media in suggestions.Take(9))
        {
            destination.Add(new FavoriteSearchResult
            {
                Media = media,
                IsSelected = IsFavoriteSelected(media)
            });
        }
    }

    private bool IsFavoriteSelected(WatchableVisualMedia media) =>
        FavoritePicks.Any(favorite =>
            favorite.Id == media.Id && favorite.MediaType == media.MediaType);

    private void SyncSelectionState()
    {
        foreach (var candidate in TopMoviePicks
                     .Concat(TopTvPicks)
                     .Concat(PopularPeoplePicks)
                     .Concat(FavoriteCandidates))
            candidate.IsSelected = IsFavoriteSelected(candidate.Media);
    }

    private void SaveFavoritePicks()
    {
        _settingsService.FavoritePicksJson = JsonSerializer.Serialize(FavoritePicks);
        _settingsService.LastDataChangedTime = DateTime.Now;
        OnPropertyChanged(nameof(FavoritePicksSummary));
    }
}
