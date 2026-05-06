using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class TrailersPageModel : BasePageModel
{
    public TrailersPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, ISettingsService settingsService)
                : base(tmdbService, connectivity, oClient, storageService, settingsService)
    {
    }

    protected override void ResetLists()
    {
        base.ResetLists();
        DataToDisplay.Clear();
    }

    public ObservableRangeCollection<WatchableVisualMedia> DataToDisplay { get; } = new();

	protected override async Task LoadData(bool isForceRefresh = false)
    {
        IsBusy = true;
        try
        {
            ResetLists();
            await _tmdbService.InitTrailers();
            DataToDisplay.AddRange([.. _tmdbService.NowPlayingMoviesTrailers.Where(x => x != null), .. _tmdbService.UpcomingMoviesTrailers.Where(x => x != null)]);
        }
        finally
        {
            IsBusy = false;
        }
    }
}