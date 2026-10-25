using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Helpers;
using Movieverse.Messages;
using Movieverse.Models;
using System.Diagnostics;
using System.Text.Json;

namespace Movieverse.PageModels;

public partial class MoviesViewModel : BasePageModel
{
    private readonly EnrichmentService _enrichmentService;
    private readonly PersonalizedPicksService _picksService;
    private readonly PersonalizedPicksAnalytics _picksAnalytics;
    private readonly IReleaseReminderService _releaseReminderService;
    private readonly IWeeklyRecapService _weeklyRecapService;
    private readonly HashSet<string> _renderedHomeSections = new(StringComparer.Ordinal);
    private bool _hasRenderedPhaseOne;
    private int _homeLoadGeneration;

    [ObservableProperty] private bool _isEmpty = false;
    [ObservableProperty] private string _emptyMessage = "";

    // The item currently shown in the 3-dot bottom sheet
    [ObservableProperty] private WatchableVisualMedia _selectedItem;
    [ObservableProperty] private bool _isQuickActionsVisible = false;

    public MoviesViewModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService,
        EnrichmentService enrichmentService,
        PersonalizedPicksService picksService,
        PersonalizedPicksAnalytics picksAnalytics,
        IReleaseReminderService releaseReminderService,
        IWeeklyRecapService weeklyRecapService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        _enrichmentService = enrichmentService;
        _picksService = picksService;
        _picksAnalytics = picksAnalytics;
        _releaseReminderService = releaseReminderService;
        _weeklyRecapService = weeklyRecapService;
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
        {
            { PageType.NowPlayingMoviesPage.ToString(),      NowPlayingMovies     },
            { PageType.UpcomingMoviesPage.ToString(),        UpcomingMovies       },
            { PageType.PopularMoviesPage.ToString(),         PopularMovies        },
            { PageType.TopRatedMoviesPage.ToString(),        TopRatedMovies       },
            { PageType.PopularPersonsPage.ToString(),        PopularPersons       },
            { PageType.NetflixOriginalsPage.ToString(),      NetflixOriginals     },
            { PageType.AmazonPrimeOriginalsPage.ToString(),  AmazonPrimeOriginals },
            { PageType.Trending.ToString(),                  Trending             },
            { PageType.Popular.ToString(),                   Popular              },
            { PageType.TopRated.ToString(),                  TopRated             },
        };
    }
    public override void NavigatedFrom()
    {
        base.NavigatedFrom();
        TemplateCommands.Register(pageKey: null, showQuickActions: null);
    }
    public override void NavigatedTo()
    {
        base.NavigatedTo();
        TemplateCommands.Register(
            pageKey: nameof(MoviesViewModel),
            showQuickActions: new RelayCommand<WatchableVisualMedia>(item =>
            {
                if (item == null) return;
                SelectedItem = item;
                IsQuickActionsVisible = true;
            }),
            watchOn: new AsyncRelayCommand<WatchableVisualMedia>(async item =>
            {
                if (item == null || item.TopProviderId == 0) return;
                await WatchProviderLauncher.LaunchAsync(_tmdbService, item.TopProviderId, item.Id, item.Name, item.MediaType);
            })
        );
    }

    // ── Collections ───────────────────────────────────────────────────────────
    public ObservableRangeCollection<WatchableVisualMedia> NowPlayingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TrendingMovies { get; } = new();
    //public ObservableRangeCollection<WatchableVisualMedia> WatchableNow { get; } = new(); // NEW
    public ObservableRangeCollection<WatchableVisualMedia> UpcomingMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PopularMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TopRatedMovies { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PopularPersons { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> NetflixOriginals { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> AmazonPrimeOriginals { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Trending { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> Popular { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TopRated { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> DiscoverItems { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> PersonalizedPicks { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> TvEpisodeUpdates { get; } = new();
    public ObservableRangeCollection<WatchableVisualMedia> WeeklyRecapItems { get; } = new();

    // ── Section list state ────────────────────────────────────────────────────
    private List<MediaList> _allMediaLists = new();

    // ── ResetLists ────────────────────────────────────────────────────────────
    protected override void ResetLists()
    {
        base.ResetLists();
        _homeLoadGeneration++;
        _hasRenderedPhaseOne = false;
        _renderedHomeSections.Clear();
        TrendingMovies.Clear();
        //WatchableNow.Clear();
        NowPlayingMovies.Clear();
        UpcomingMovies.Clear();
        PopularMovies.Clear();
        TopRatedMovies.Clear();
        PopularPersons.Clear();
        NetflixOriginals.Clear();
        AmazonPrimeOriginals.Clear();
        Popular.Clear();
        TopRated.Clear();
        DiscoverItems.Clear();
        PersonalizedPicks.Clear();
        TvEpisodeUpdates.Clear();
        WeeklyRecapItems.Clear();
    }

    // ── LoadData ──────────────────────────────────────────────────────────────
    protected override async Task LoadData(bool isForceRefresh = false)
    {
        var reg = _settingsService.Region;
        var lang = _settingsService.Language;

        ResetLists();
        var loadGeneration = _homeLoadGeneration;
        IsEmpty = false;

        _allMediaLists = new List<MediaList>
        {
            new() { Title = "Trending movies", Page = nameof(PageType.TrendingMoviesPage), Container = TrendingMovies },
            new() { Title = "Now playing movies", Page = nameof(PageType.NowPlayingMoviesPage), Container = NowPlayingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },
            new() { Title = "Upcoming movies", Page = nameof(PageType.UpcomingMoviesPage), Container = UpcomingMovies, ExtraInfo1 = reg, ExtraInfo2 = lang == "All" ? "" : lang },
            new() { Title = "Discover by Genre", Container = DiscoverItems },
            new() { Title = "Netflix originals", Page = nameof(PageType.NetflixOriginalsPage), Container = NetflixOriginals, ExtraInfo1 = lang },
            new() { Title = "Prime Originals", Page = nameof(PageType.AmazonPrimeOriginalsPage), Container = AmazonPrimeOriginals, ExtraInfo1 = lang },
            new() { Title = "Top rated movies", Page = nameof(PageType.TopRatedMoviesPage), Container = TopRatedMovies },
            new() { Title = "Top rated TV shows", Page = nameof(PageType.TopRated), Container = TopRated },
            new() { Title = "Popular people", Page = nameof(PageType.PopularPersonsPage), Container = PopularPersons },
            new() { Title = "Popular movies", Page = nameof(PageType.PopularMoviesPage), Container = PopularMovies },
            new() { Title = "Popular TV shows", Page = nameof(PageType.Popular), Container = Popular, ExtraInfo1 = lang }
        };
        _hasRenderedPhaseOne = true;

        // Start full TMDB init — fire and forget, we await Phase1 separately
        var initTask = _tmdbService.Init(isForceRefresh);

        // Also ensure StorageService is ready so we can stamp watchlist state
        // This is fast (in-memory after first Init) and runs in parallel with TMDB
        var storageTask = _storageService.Init();

        // Wait max 5 seconds for Phase 1 (Trending + NowPlaying)
        // After 5s we proceed with whatever loaded — could be empty on bad network
        await Task.WhenAny(_tmdbService.Phase1Complete, Task.Delay(TimeSpan.FromSeconds(5)));

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            AddInitialHomeFeedSections();
        });

        // ── Wait for TMDB data; storage can finish while sections render ────
        await initTask;

        // ── Total failure check ───────────────────────────────────────────────
        if (!_tmdbService.TrendingMovies.Any()
            && !_tmdbService.NowPlayingMovies.Any()
            && !_tmdbService.PopularMovies.Any())
        {
            await storageTask;
            IsEmpty = true;
            EmptyMessage = _connectivity.NetworkAccess != NetworkAccess.Internet
                ? "No internet connection.\nPlease check your network and pull to refresh."
                : "Could not load content.\nPlease pull to refresh.";
            return;
        }

        // ── Update Phase 1 containers if they were empty when rendered ────────
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (!TrendingMovies.Any() && _tmdbService.TrendingMovies.Any())
                TrendingMovies.AddRange(_tmdbService.TrendingMovies);
            if (!NowPlayingMovies.Any() && _tmdbService.NowPlayingMovies.Any())
                NowPlayingMovies.AddRange(_tmdbService.NowPlayingMovies);
        });

        var completedHomeSections = _tmdbService.GetCompletedHomeFeedSections();
        await MainThread.InvokeOnMainThreadAsync(() =>
            AddCompletedHomeFeedSections(completedHomeSections));

        // ── Stamp enrichment + watchlist state on Phase 1 items ──────────────
        // StampFromCacheAsync reads persisted provider data from disk cache —
        // on second launch this makes provider badges appear instantly with no API calls.
        // StampWatchlistState uses in-memory HashSet — O(1) per item, no I/O.
        await _enrichmentService.StampFromCacheAsync(TrendingMovies);
        await _enrichmentService.StampFromCacheAsync(NowPlayingMovies);

        // Stamp enrichment + watchlist state on Phase 2 items
        await _enrichmentService.StampFromCacheAsync(_tmdbService.PopularMovies);
        await _enrichmentService.StampFromCacheAsync(_tmdbService.TopRatedMovies);

        await storageTask;
        _enrichmentService.StampWatchlistState(TrendingMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(NowPlayingMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(_tmdbService.PopularMovies, MediaType.Movie);
        _enrichmentService.StampWatchlistState(_tmdbService.TopRatedMovies, MediaType.Movie);

        await LoadPersonalizedPicksAsync();
        _ = LoadTvEpisodeUpdatesAsync(loadGeneration);
        _ = LoadWeeklyRecapAsync(loadGeneration);

        const int itemsToPrefetch = 10;
        _ = Task.Run(async () =>
        {
            // Small delay so the UI fully settles before background work starts
            await Task.Delay(1500);

            // Enqueue top items for provider enrichment
            var itemsToEnrich = _tmdbService.TrendingMovies.Take(itemsToPrefetch)
                .Concat(_tmdbService.NowPlayingMovies.Take(itemsToPrefetch))
                .Concat(_tmdbService.PopularMovies.Take(itemsToPrefetch))
                .ToList();

            _enrichmentService.Enqueue(itemsToEnrich);

            // Prefetch the visible trending items without warming every home-feed section.
            await _tmdbService.PrefetchAsync(
                _tmdbService.TrendingMovies.Take(itemsToPrefetch));
        });
    }

    private async Task LoadWeeklyRecapAsync(int loadGeneration)
    {
        var now = DateTime.Now;
        var reminders = await _releaseReminderService.GetRemindersAsync();
        var upcomingReleases = reminders
            .Where(reminder => reminder.ReleaseDate.Date >= now.Date &&
                               reminder.ReleaseDate.Date <= now.Date.AddDays(7))
            .OrderBy(reminder => reminder.ReleaseDate)
            .Select(reminder => new WatchableVisualMedia
            {
                Id = reminder.MediaId,
                Name = reminder.Title,
                MediaType = reminder.MediaType,
                Image = reminder.Image,
                Backdrop = reminder.Backdrop,
                ExtraInfo = $"Releases {reminder.ReleaseDate:ddd, MMM d}"
            })
            .ToList();
        var listUpdates = _weeklyRecapService.GetRecentListUpdates(now)
            .Select(activity => new WatchableVisualMedia
            {
                Id = activity.MediaId,
                Name = activity.Title,
                MediaType = activity.MediaType,
                Image = activity.Image,
                ExtraInfo = $"{activity.Action} · {activity.Collection}"
            })
            .ToList();
        var recapItems = upcomingReleases
            .Concat(listUpdates)
            .DistinctBy(item => $"{item.MediaType}:{item.Id}")
            .Take(10)
            .ToList();

        if (recapItems.Count == 0 || loadGeneration != _homeLoadGeneration)
            return;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (loadGeneration != _homeLoadGeneration)
                return;

            WeeklyRecapItems.AddRange(recapItems);
            var section = new MediaList
            {
                Title = "Your week",
                ExtraInfo1 = $"{upcomingReleases.Count} releases",
                ExtraInfo2 = $"{listUpdates.Count} list updates",
                Container = WeeklyRecapItems,
                Items = recapItems
            };
            var episodeIndex = MovieListsToDisplay.IndexOf(
                MovieListsToDisplay.FirstOrDefault(item => item.Title == "New from your TV watchlist"));
            var picksIndex = MovieListsToDisplay.IndexOf(
                MovieListsToDisplay.FirstOrDefault(item => item.Title == "What should I watch?"));
            var insertIndex = episodeIndex >= 0
                ? episodeIndex + 1
                : picksIndex >= 0
                    ? picksIndex + 1
                    : 0;
            MovieListsToDisplay.Insert(insertIndex, section);
        });
    }

    private async Task LoadTvEpisodeUpdatesAsync(int loadGeneration)
    {
        var shows = _storageService.GetWatchlist(MediaType.Tv).ToList();
        if (shows.Count == 0)
            return;

        using var concurrencyLimit = new SemaphoreSlim(4);
        var updateTasks = shows.Select(async show =>
        {
            await concurrencyLimit.WaitAsync();
            try
            {
                var details = await _tmdbService.GetTvShow(show.Id);
                if (details == null)
                    return null;

                var lastEpisode = details.LastEpisodeToAir == null
                    ? null
                    : new TvEpisodeSnapshot(
                        details.LastEpisodeToAir.SeasonNumber,
                        details.LastEpisodeToAir.EpisodeNumber,
                        details.LastEpisodeToAir.Name,
                        details.LastEpisodeToAir.AirDate);
                var nextEpisode = details.NextEpisodeToAir == null
                    ? null
                    : new TvEpisodeSnapshot(
                        details.NextEpisodeToAir.SeasonNumber,
                        details.NextEpisodeToAir.EpisodeNumber,
                        details.NextEpisodeToAir.Name,
                        details.NextEpisodeToAir.AirDate);

                return TvEpisodeTracker.CreateUpdate(show, lastEpisode, nextEpisode, DateTime.Today);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Could not load episode updates for '{show.Name}': {ex.Message}");
                return null;
            }
            finally
            {
                concurrencyLimit.Release();
            }
        });

        var updates = (await Task.WhenAll(updateTasks))
            .Where(item => item != null)
            .ToList();
        if (updates.Count == 0 || loadGeneration != _homeLoadGeneration)
            return;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (loadGeneration != _homeLoadGeneration)
                return;

            TvEpisodeUpdates.AddRange(updates);
            var section = new MediaList
            {
                Title = "New from your TV watchlist",
                Container = TvEpisodeUpdates,
                Items = updates
            };
            var picksIndex = MovieListsToDisplay.IndexOf(
                MovieListsToDisplay.FirstOrDefault(item => item.Title == "What should I watch?"));
            var trendingIndex = MovieListsToDisplay.IndexOf(
                MovieListsToDisplay.FirstOrDefault(item => item.Title == "Trending movies"));
            var insertIndex = picksIndex >= 0 ? picksIndex + 1 : trendingIndex + 1;
            MovieListsToDisplay.Insert(Math.Max(0, insertIndex), section);
        });
    }

    private async Task LoadPersonalizedPicksAsync()
    {
        var watched = _storageService.GetHistorylist(MediaType.Movie)
            .Concat(_storageService.GetHistorylist(MediaType.Tv)).ToList();
        var watchlisted = _storageService.GetWatchlist(MediaType.Movie)
            .Concat(_storageService.GetWatchlist(MediaType.Tv)).ToList();
        List<FavoritePreference> favoritePreferences;
        try
        {
            favoritePreferences = JsonSerializer.Deserialize<List<FavoritePreference>>(
                _settingsService.FavoritePicksJson) ?? new List<FavoritePreference>();
        }
        catch (JsonException ex)
        {
            Debug.WriteLine($"Could not load onboarding favorites: {ex.Message}");
            favoritePreferences = new List<FavoritePreference>();
        }

        var preferredTitles = favoritePreferences
            .Where(item => item.MediaType is MediaType.Movie or MediaType.Tv)
            .Select(item => new WatchableVisualMedia
            {
                Id = item.Id,
                Name = item.Name,
                Image = item.Image,
                MediaType = item.MediaType,
                GenreIds = item.GenreIds
            })
            .ToList();
        var profileItems = watched.Concat(watchlisted).Concat(preferredTitles).ToList();

        var profileGenres = profileItems
            .SelectMany(item => item.GenreIds ?? new List<int>())
            .ToHashSet();
        foreach (var item in profileItems.Where(item => item.GenreIds == null || item.GenreIds.Count == 0).Take(6))
        {
            try
            {
                var genreIds = item.MediaType == MediaType.Tv
                    ? (await _tmdbService.GetTvShow(item.Id))?.Genres?.Select(genre => genre.Id)
                    : (await _tmdbService.GetMovieAsync(item.Id))?.Genres?.Select(genre => genre.Id);
                if (genreIds != null)
                    profileGenres.UnionWith(genreIds);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Could not load recommendation profile for {item.Id}: {ex.Message}");
            }
        }

        var candidates = new Dictionary<string, RecommendationCandidate>(StringComparer.Ordinal);
        void AddCandidate(WatchableVisualMedia media, int? favoritePersonId = null, string favoritePersonName = null)
        {
            if (media == null || media.Id <= 0 || media.MediaType is not (MediaType.Movie or MediaType.Tv))
                return;

            var key = RecommendationRanker.Key(media);
            if (!candidates.TryGetValue(key, out var candidate))
                candidates[key] = candidate = new RecommendationCandidate { Media = media };
            if (favoritePersonId.HasValue)
                candidate.FavoritePersonIds.Add(favoritePersonId.Value);
            if (!string.IsNullOrWhiteSpace(favoritePersonName))
                candidate.FavoritePersonNames.Add(favoritePersonName);
        }

        foreach (var media in _tmdbService.TrendingMovies
                     .Concat(_tmdbService.NowPlayingMovies)
                     .Concat(_tmdbService.PopularMovies)
                     .Concat(_tmdbService.TopRatedMovies)
                     .Concat(_tmdbService.PopularTvShows)
                     .Concat(_tmdbService.TopRatedTvShows))
            AddCandidate(media);

        var favoritePeople = _storageService.GetFavoritePersonList()
            .Concat(favoritePreferences
                .Where(item => item.MediaType == MediaType.People)
                .Select(item => new WatchableVisualMedia
                {
                    Id = item.Id,
                    Name = item.Name,
                    Image = item.Image,
                    MediaType = MediaType.People
                }))
            .DistinctBy(item => item.Id)
            .Take(5);
        foreach (var favorite in favoritePeople)
        {
            try
            {
                var person = await _tmdbService.GetPersonAsync(favorite.Id);
                if (person?.MovieCredits?.Cast is { } movieCredits)
                {
                    foreach (var credit in movieCredits.Take(12))
                    {
                        AddCandidate(new WatchableVisualMedia
                        {
                            Id = credit.Id,
                            Name = credit.Title,
                            MediaType = MediaType.Movie,
                            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), credit.PosterPath),
                            TmdbRating = "",
                            GenreIds = new List<int>()
                        }, favorite.Id, favorite.Name);
                    }
                }

                if (person?.TvCredits?.Cast is { } tvCredits)
                {
                    foreach (var credit in tvCredits.Take(12))
                    {
                        AddCandidate(new WatchableVisualMedia
                        {
                            Id = credit.Id,
                            Name = credit.Name,
                            MediaType = MediaType.Tv,
                            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), credit.PosterPath),
                            TmdbRating = "",
                            GenreIds = new List<int>()
                        }, favorite.Id, favorite.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Could not load recommendations for favorite person {favorite.Id}: {ex.Message}");
            }
        }

        await _enrichmentService.StampFromCacheAsync(candidates.Values.Select(candidate => candidate.Media));
        var selectedProviders = _settingsService.SelectedStreamingProviderIds;
        if (selectedProviders.Count > 0)
        {
            var needsProviderData = candidates.Values
                .Where(candidate => !selectedProviders.Contains(candidate.Media.TopProviderId))
                .OrderByDescending(candidate => candidate.FavoritePersonIds.Count)
                .ThenByDescending(candidate => double.TryParse(candidate.Media.TmdbRating, out var rating) ? rating : 0)
                .Take(20)
                .ToList();
            using var throttle = new SemaphoreSlim(4);
            await Task.WhenAll(needsProviderData.Select(async candidate =>
            {
                await throttle.WaitAsync();
                try
                {
                    var providers = await _tmdbService.GetWatchProvidersAsync(
                        candidate.Media.Id, candidate.Media.MediaType == MediaType.Tv);
                    var provider = providers.FirstOrDefault(item => selectedProviders.Contains(item.ProviderId));
                    if (provider != null)
                    {
                        candidate.Media.TopProviderId = provider.ProviderId;
                        candidate.Media.TopProviderName = provider.ProviderName;
                        candidate.Media.TopProviderLogo = provider.LogoUrl;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Could not load provider for pick {candidate.Media.Id}: {ex.Message}");
                }
                finally
                {
                    throttle.Release();
                }
            }));
        }

        var dismissed = _picksService.GetDismissedKeys();
        var items = RecommendationRanker.Rank(
            candidates.Values,
            watched.Concat(preferredTitles).Select(RecommendationRanker.Key).ToHashSet(StringComparer.Ordinal),
            watchlisted.Select(RecommendationRanker.Key).ToHashSet(StringComparer.Ordinal),
            profileGenres,
            selectedProviders,
            dismissed,
            limit: 10);

        if (items.Count == 0)
            return;

        PersonalizedPicks.AddRange(items);
        var index = _allMediaLists.FindIndex(section => section.Title == "Trending movies");
        var picksSection = new MediaList
        {
            Title = "What should I watch?",
            Container = PersonalizedPicks,
            Items = items
        };
        MovieListsToDisplay.Insert(index < 0 ? 0 : index + 1, picksSection);
    }

    [RelayCommand]
    private async Task OpenPickDetails(WatchableVisualMedia item)
    {
        if (item == null)
            return;

        _picksAnalytics.TrackDetailVisit(item.MediaType);
        await GoToDetails(item);
    }

    [RelayCommand]
    private void DismissPick(WatchableVisualMedia item)
    {
        if (item == null)
            return;

        _picksService.Dismiss(item);
        PersonalizedPicks.Remove(item);
        UpdatePicksSection();
    }

    [RelayCommand]
    private async Task SavePick(WatchableVisualMedia item)
    {
        if (item == null || !await RequireWriteAccessAsync())
            return;

        var collection = item.MediaType == MediaType.Tv
            ? StorageService.WatchlistSeries
            : StorageService.WatchlistMovie;
        try
        {
            await _storageService.AddToStorage(collection, item);
            item.IsOnWatchlist = true;
            _enrichmentService.UpdateWatchlistState(item, true);
            _settingsService.LastDataChangedTime = DateTime.Now;
            _picksAnalytics.TrackSaved(item.MediaType);
            WeakReferenceMessenger.Default.Send(new WatchlistChangedMessage(item.MediaType));
            PersonalizedPicks.Remove(item);
            UpdatePicksSection();
            ShowSnackbar($"'{item.Name}' added to watchlist");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not save personalized pick: {ex.Message}");
            ShowSnackbar($"Could not add '{item.Name}' to your watchlist. Please try again.");
        }
    }

    private void UpdatePicksSection()
    {
        var section = MovieListsToDisplay.FirstOrDefault(item => item.Title == "What should I watch?");
        if (section == null)
            return;
        section.Items = PersonalizedPicks.ToList();
        if (PersonalizedPicks.Count == 0)
            MovieListsToDisplay.Remove(section);
    }

    private void AddInitialHomeFeedSections()
    {
        if (!_hasRenderedPhaseOne)
            return;

        var sectionsToAdd = new List<MediaList>();
        AddSection("Trending movies", _tmdbService.TrendingMovies);
        AddSection("Now playing movies", _tmdbService.NowPlayingMovies);
        MovieListsToDisplay.AddRange(sectionsToAdd);

        void AddSection(string title, List<WatchableVisualMedia> items)
        {
            var section = _allMediaLists.FirstOrDefault(item => item.Title == title);
            if (section == null || !_renderedHomeSections.Add(title))
                return;

            var sectionItems = items.Take(10).ToList();
            section.Items = sectionItems;
            if (sectionItems.Count > 0)
                section.Container.AddRange(sectionItems);
            sectionsToAdd.Add(section);
        }
    }

    private void AddCompletedHomeFeedSections(
        IReadOnlyDictionary<string, List<WatchableVisualMedia>> completedSections)
    {
        if (!_hasRenderedPhaseOne)
            return;

        var sectionsToAdd = new List<MediaList>();
        foreach (var section in _allMediaLists)
        {
            if (_renderedHomeSections.Contains(section.Title) ||
                !completedSections.TryGetValue(section.Title, out var items))
                continue;

            _renderedHomeSections.Add(section.Title);
            var sectionItems = section.Title == "Discover by Genre"
                ? items
                : items.Take(10).ToList();
            if (sectionItems.Count == 0)
                continue;

            section.Items = sectionItems;
            section.Container.AddRange(sectionItems);
            sectionsToAdd.Add(section);
        }

        if (sectionsToAdd.Count > 0)
            MovieListsToDisplay.AddRange(sectionsToAdd);
    }

    // ── Quick Actions (3-dot menu) ────────────────────────────────────────────

    /// <summary>
    /// Shows the 3-dot bottom sheet for a movie card.
    /// Bound to the ⋮ button on TrendingMoviesTemplate and MovieListTemplate.
    /// </summary>
    //[RelayCommand]
    //private void ShowQuickActions(WatchableVisualMedia item)
    //{
    //    if (item == null) return;
    //    SelectedItem = item;
    //    IsQuickActionsVisible = true;
    //}

    [RelayCommand]
    private void DismissQuickActions()
    {
        IsQuickActionsVisible = false;
        SelectedItem = null;
    }

    /// <summary>
    /// Toggles watchlist state for the selected item from the 3-dot menu.
    /// Updates in-memory state immediately so UI reflects change without reload.
    /// </summary>
    [RelayCommand]
    private async Task QuickToggleWatchlist()
    {
        if (SelectedItem == null) return;
        if (!await RequireWriteAccessAsync())
        {
            IsQuickActionsVisible = false;
            return;
        }

        var item = SelectedItem;
        var collection = item.MediaType == MediaType.Tv
            ? StorageService.WatchlistSeries
            : StorageService.WatchlistMovie;

        try
        {
            if (item.IsOnWatchlist)
            {
                await _storageService.RemoveFromStorage(collection, item);
                _enrichmentService.UpdateWatchlistState(item, isOnWatchlist: false);
                ShowSnackbar($"'{item.Name}' removed from watchlist");
            }
            else
            {
                await _storageService.AddToStorage(collection, item);
                _enrichmentService.UpdateWatchlistState(item, isOnWatchlist: true);
                ShowSnackbar($"'{item.Name}' added to watchlist");
            }

            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new WatchlistChangedMessage(item.MediaType));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"QuickToggleWatchlist error: {ex.Message}");
        }
        finally
        {
            IsQuickActionsVisible = false;
        }
    }

    /// <summary>
    /// Toggles history state for the selected item from the 3-dot menu.
    /// </summary>
    [RelayCommand]
    private async Task QuickToggleHistory()
    {
        if (SelectedItem == null) return;
        if (!await RequireWriteAccessAsync())
        {
            IsQuickActionsVisible = false;
            return;
        }

        var item = SelectedItem;
        var collection = item.MediaType == MediaType.Tv
            ? StorageService.HistorySeries
            : StorageService.HistoryMovie;

        try
        {
            if (item.IsOnHistory)
            {
                await _storageService.RemoveFromStorage(collection, item);
                _enrichmentService.UpdateHistoryState(item, isOnHistory: false);
                ShowSnackbar($"'{item.Name}' removed from history", showHistory: true);
            }
            else
            {
                await _storageService.AddToStorage(collection, item);
                _enrichmentService.UpdateHistoryState(item, isOnHistory: true);
                ShowSnackbar($"'{item.Name}' added to history", showHistory: true);
            }

            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new HistoryChangedMessage(item.MediaType));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"QuickToggleHistory error: {ex.Message}");
        }
        finally
        {
            IsQuickActionsVisible = false;
        }
    }

    /// <summary>
    /// Launches the streaming app for a watchable item directly from the main page.
    /// Bound to the Watch On button on TrendingMoviesTemplate and WatchableNowTemplate.
    /// </summary>
    [RelayCommand]
    private async Task WatchOn(WatchableVisualMedia item)
    {
        if (item == null || item.TopProviderId == 0) return;
        await WatchProviderLauncher.LaunchAsync(_tmdbService, item.TopProviderId, item.Id, item.Name, item.MediaType);
    }

    // ── Other commands ────────────────────────────────────────────────────────

    [RelayCommand]
    private Task LoadMore() => Task.CompletedTask;

    [RelayCommand]
    private async Task Search()
    {
        await Shell.Current.GoToAsync(nameof(SearchPage));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ShowSnackbar(string message, bool showHistory = false)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var snackbar = Snackbar.Make(
                message,
                actionButtonText: "VIEW",
                action: () =>
                {
                    if (Application.Current.MainPage is AppShell shell)
                    {
                        if (showHistory)
                            shell.OpenHistory();
                        else
                            shell.OpenWatchlist();
                    }
                },
                duration: TimeSpan.FromSeconds(3),
                visualOptions: new SnackbarOptions { CornerRadius = new CornerRadius(10) });

            await snackbar.Show();
        });
    }
}