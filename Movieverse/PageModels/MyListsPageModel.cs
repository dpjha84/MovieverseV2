using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Helpers;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class MyListsPageModel : BasePageModel
{
    [ObservableProperty] private bool _hasLists;
    [ObservableProperty] private bool _showEmptyMessage;
    [ObservableProperty] private string _emptyMessage;
    private readonly IReleaseReminderService _releaseReminderService;
    private readonly Dictionary<MediaList, List<WatchableVisualMedia>> _allListItems = new();
    [ObservableProperty] private bool _isMovieAndTvSelected = true;
    [ObservableProperty] private bool _isMovieSelected;
    [ObservableProperty] private bool _isTvSelected;

    private MediaTypeFilter _selectedFilter = MediaTypeFilter.MovieAndTv;

    private enum MediaTypeFilter
    {
        MovieAndTv,
        Movie,
        Tv
    }

    public MyListsPageModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService,
        IReleaseReminderService releaseReminderService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
        _releaseReminderService = releaseReminderService;
    }

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        ResetLists();
        _allListItems.Clear();
        HasLists = false;

        await _storageService.Init(forceRefresh: isForceRefresh);

        AddBuiltInList("Watchlist", GetAllWatchlistItems());
        AddBuiltInList("History", GetAllHistoryItems());
        AddBuiltInList("Favorite People", _storageService.GetFavoritePersonList().ToList());
        HasLists = true;

        if (!_storageService.CanWrite)
        {
            await AddReleaseRemindersAsync();
            EmptyMessage = "Log in to sync and view your custom lists.";
            ShowEmptyMessage = true;
            return;
        }

        var lists = await _storageService.GetCustomMediaLists();
        var listContents = await Task.WhenAll(lists.Select(async list => new
        {
            List = list,
            Items = await _storageService.GetCustomMediaListItems(list.Id)
        }));

        foreach (var listContent in listContents)
        {
            AddMediaList(CreateMediaList(
                listContent.List.Name,
                listContent.Items,
                listContent.List.Id,
                listContent.List.Description));
        }

        EmptyMessage = "No custom lists yet. Create one from a title's details page.";
        ShowEmptyMessage = lists.Count == 0;
        await AddReleaseRemindersAsync();
    }

    [RelayCommand]
    private void SelectMediaFilter(string filter)
    {
        _selectedFilter = filter switch
        {
            "Movie" => MediaTypeFilter.Movie,
            "TV" => MediaTypeFilter.Tv,
            _ => MediaTypeFilter.MovieAndTv
        };

        IsMovieAndTvSelected = _selectedFilter == MediaTypeFilter.MovieAndTv;
        IsMovieSelected = _selectedFilter == MediaTypeFilter.Movie;
        IsTvSelected = _selectedFilter == MediaTypeFilter.Tv;

        foreach (var (list, allItems) in _allListItems)
        {
            var visibleItems = allItems
                .Where(item => IsVisibleForSelectedFilter(item.MediaType))
                .ToList();
            list.Items = visibleItems;
            list.ExtraInfo1 = visibleItems.Count.ToString();
            list.Container.ReplaceRange(visibleItems);
        }
    }

    private bool IsVisibleForSelectedFilter(MediaType mediaType)
    {
        if (mediaType == MediaType.People)
            return true;

        if (_selectedFilter == MediaTypeFilter.MovieAndTv)
            return true;

        if (_selectedFilter == MediaTypeFilter.Movie)
            return mediaType == MediaType.Movie;

        return mediaType is MediaType.Tv or MediaType.Season or MediaType.Episode;
    }

    private async Task AddReleaseRemindersAsync()
    {
        var reminders = await _releaseReminderService.GetRemindersAsync();
        if (reminders.Count == 0)
            return;

        var items = reminders.Select(reminder => new WatchableVisualMedia
        {
            Id = reminder.MediaId,
            Name = reminder.Title,
            MediaType = reminder.MediaType,
            Image = reminder.Image,
            Backdrop = reminder.Backdrop,
            ExtraInfo = $"Releases {reminder.ReleaseDate:dd MMM yyyy}"
        }).ToList();

        AddMediaList(CreateMediaList("Release Reminders", items));
    }

    private static MediaList CreateMediaList(
        string title,
        List<WatchableVisualMedia> items,
        string listId = null,
        string description = null) =>
        new()
        {
            Title = title,
            ListId = listId,
            ExtraInfo2 = description,
            ExtraInfo1 = items.Count.ToString(),
            Container = new ObservableRangeCollection<WatchableVisualMedia>(items),
            Items = items
        };

    private List<WatchableVisualMedia> GetAllWatchlistItems() =>
        _storageService.GetWatchlist()
            .Concat(_storageService.GetWatchlist(MediaType.Tv))
            .Concat(_storageService.GetWatchlist(MediaType.Season))
            .Concat(_storageService.GetWatchlist(MediaType.Episode))
            .ToList();

    private List<WatchableVisualMedia> GetAllHistoryItems() =>
        _storageService.GetHistorylist()
            .Concat(_storageService.GetHistorylist(MediaType.Tv))
            .Concat(_storageService.GetHistorylist(MediaType.Season))
            .Concat(_storageService.GetHistorylist(MediaType.Episode))
            .ToList();

    private void AddBuiltInList(string title, List<WatchableVisualMedia> items)
    {
        AddMediaList(CreateMediaList(title, items));
    }

    private void AddMediaList(MediaList list)
    {
        _allListItems[list] = list.Items.ToList();
        MovieListsToDisplay.Add(list);
        if (_selectedFilter != MediaTypeFilter.MovieAndTv)
            ApplyFilterToList(list);
    }

    private void ApplyFilterToList(MediaList list)
    {
        var visibleItems = _allListItems[list]
            .Where(item => IsVisibleForSelectedFilter(item.MediaType))
            .ToList();
        list.Items = visibleItems;
        list.ExtraInfo1 = visibleItems.Count.ToString();
        list.Container.ReplaceRange(visibleItems);
    }

    [RelayCommand]
    private async Task OpenList(MediaList list)
    {
        if (IsBusy || list?.Items == null || list.Items.Count == 0)
            return;

        IsBusy = true;
        try
        {
            var items = new ObservableRangeCollection<WatchableVisualMedia>(list.Items);
            await Shell.Current.GoToAsync(
                nameof(ItemsPage),
                true,
                new Dictionary<string, object>
                {
                    { nameof(ItemsPageModel.Items), items },
                    { nameof(ItemsPageModel.ItemsTitle), list.Title },
                    { nameof(ItemsPageModel.CustomListId), list.ListId ?? string.Empty }
                });
        }
        finally
        {
            IsBusy = false;
        }
    }
}
