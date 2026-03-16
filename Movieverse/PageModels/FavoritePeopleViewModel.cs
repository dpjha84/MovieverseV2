using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class FavoritePeoplePageModel : BasePageModel
{
    public FavoritePeoplePageModel(
        TmdbService tmdbService,
        IConnectivity connectivity,
        OClient oClient,
        StorageService storageService)
        : base(tmdbService, connectivity, oClient, storageService)
    {
        WeakReferenceMessenger.Default.Register<FavoriteListChangedMessage>(this, (r, m) =>
        {
            // Reset the flag so Appearing() will trigger a reload
            _dataLoaded = false;
        });
    }
    public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

    protected override void ResetLists()
    {
        base.ResetLists();
        FavoritePeople.Clear();
    }

    protected override async Task LoadData()
    {
        FavoritePeople.Clear();
        //await _storageService.Init();
        var data = _storageService.GetFavoritePersonList().ToList();
        FavoritePeople.AddRange(data);
        //MovieListsToDisplay.AddRange(mediaLists);
        //foreach (var list in MovieListsToDisplay)
        //    if (list.Items != null)
        //        list.Container.AddRange(list.Items);
    }
}
