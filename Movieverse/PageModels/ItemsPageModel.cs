using CommunityToolkit.Mvvm.ComponentModel;
using Movieverse.Models;

namespace Movieverse.PageModels;

[QueryProperty("Items", nameof(Items))]
[QueryProperty("ItemsTitle", nameof(ItemsTitle))]
public partial class ItemsPageModel : BasePageModel
{
    [ObservableProperty] private ObservableRangeCollection<WatchableVisualMedia> _items = new();
    [ObservableProperty] private string _itemsTitle = "All items";

    public ItemsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, ISettingsService settingsService) : base(
        tmdbService, connectivity, oClient, storageService, settingsService)
    {
    }

    public ObservableRangeCollection<WatchableVisualMedia> DataCollection { get; set; } = new();

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        DataCollection.AddRange(Items);
    }

    //[RelayCommand]
    //private Task Apearing()
    //{
    //    if (!_dataLoaded)
    //    {
    //        DataCollection.AddRange(Items);
    //        _dataLoaded = true;
    //    }

    //    return Task.CompletedTask;
    //}
}