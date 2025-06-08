using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class TrailersPageModel : BasePageModel
{
	public TrailersPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService)
				: base(tmdbService, connectivity, oClient, storageService)
    {
    }

    protected override void ResetLists()
    {
        base.ResetLists();
    }

    public ObservableRangeCollection<WatchableVisualMedia> DataToDisplay { get; } = new();

    [RelayCommand]
    private async Task Appearing()
    {
        IsBusy = true;
        try
        {
            if (!_dataLoaded)
            {
                await tmdbService.InitTrailers();
                _dataLoaded = true;
                Refresh();
            }
            // This means we are being navigated to
            else if (!_isNavigatedTo)
            {
                //Refresh();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
    [RelayCommand]
    private void NavigatedTo() => _isNavigatedTo = true;

    [RelayCommand]
    private void NavigatedFrom() => _isNavigatedTo = false;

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
    public void LoadData()
	{
		IsBusy = true;
		try
		{
			ResetLists();
            DataToDisplay.AddRange([.. tmdbService.NowPlayingMoviesTrailers.Where(x => x != null), .. tmdbService.UpcomingMoviesTrailers.Where(x => x != null)]);
        }
		finally
		{
			IsBusy = false;
		}
	}
}