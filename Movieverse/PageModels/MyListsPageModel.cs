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

    public MyListsPageModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService,
        ISettingsService settingsService)
        : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
    }

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        ResetLists();
        HasLists = false;

        if (!_storageService.CanWrite)
        {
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
            var items = listContent.Items;
            var container = new ObservableRangeCollection<WatchableVisualMedia>(items);
            MovieListsToDisplay.Add(new MediaList
            {
                Title = listContent.List.Name,
                ListId = listContent.List.Id,
                ExtraInfo1 = items.Count.ToString(),
                Container = container,
                Items = items
            });
        }

        HasLists = MovieListsToDisplay.Count > 0;
        EmptyMessage = "No custom lists yet. Create one from a title's details page.";
        ShowEmptyMessage = !HasLists;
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
                    { nameof(ItemsPageModel.ItemsTitle), list.Title }
                });
        }
        finally
        {
            IsBusy = false;
        }
    }
}
