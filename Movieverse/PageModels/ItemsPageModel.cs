using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels;

[QueryProperty("Items", nameof(Items))]
public partial class ItemsPageModel : BasePageModel
{
    private bool _isNavigatedTo;
    private bool _dataLoaded;
    [ObservableProperty] private ObservableRangeCollection<WatchableVisualMedia> _items = new();

    public ItemsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService) : base(
        tmdbService, connectivity, oClient, storageService)
    {
    }

    public ObservableRangeCollection<WatchableVisualMedia> DataCollection { get; set; } = new();

    [RelayCommand]
    private Task Apearing()
    {
        if (!_dataLoaded)
        {
            DataCollection.AddRange(Items);
            _dataLoaded = true;
        }
        
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void NavigatedTo() =>
           _isNavigatedTo = true;

    [RelayCommand]
    private void NavigatedFrom() =>
        _isNavigatedTo = false;
}