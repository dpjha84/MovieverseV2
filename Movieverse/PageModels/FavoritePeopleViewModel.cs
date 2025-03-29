using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
	}
	public ObservableRangeCollection<WatchableVisualMedia> FavoritePeople { get; } = new();

	protected override void ResetLists()
	{
		base.ResetLists();
		FavoritePeople.Clear();
	}

    private void NavigatedTo() =>
           _isNavigatedTo = true;

    [RelayCommand]
    private void NavigatedFrom() =>
        _isNavigatedTo = false;

    [RelayCommand]
    private void Appearing()
    {
        IsBusy = true;
        //if (!_isNavigatedTo)
        //    await _tmdbService.Init();
        //await Refresh();
        LoadData();
        IsBusy = false;
    }

    [RelayCommand]
    private void Refresh()
    {
        try
        {
            IsRefreshing = true;
            IsBusy = true;
            LoadData();
        }
        finally
        {
            IsRefreshing = false;
            IsBusy = false;
        }
    }

    private void LoadData()
	{
		FavoritePeople.Clear();
		var data = _storageService.GetFavoritePersonList().ToList();
		FavoritePeople.AddRange(data);
        //MovieListsToDisplay.AddRange(mediaLists);
        //foreach (var list in MovieListsToDisplay)
        //    if (list.Items != null)
        //        list.Container.AddRange(list.Items);
    }
}
