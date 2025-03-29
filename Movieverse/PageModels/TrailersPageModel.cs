using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;
using System.Globalization;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Movies;
using MediaType = Movieverse.Models.MediaType;

namespace Movieverse.PageModels;

public partial class TrailersPageModel : BasePageModel
{
	public TrailersPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService)
				: base(tmdbService, connectivity, oClient, storageService)
    {
        pageToDataMapping = new Dictionary<string, ObservableRangeCollection<WatchableVisualMedia>>
            {
                { "NowPlayingTrailersPage", NowPlayingTrailers },
                { "UpcomingTrailersPage", UpcomingTrailers }
            };
    }

    protected override void ResetLists()
    {
        base.ResetLists();
        NowPlayingTrailers.Clear();
        UpcomingTrailers.Clear();
    }

    public ObservableRangeCollection<WatchableVisualMedia> NowPlayingTrailers { get; } = new();
	public ObservableRangeCollection<WatchableVisualMedia> UpcomingTrailers { get; } = new();
    //public ObservableRangeCollection<MediaList> MovieListsToDisplay { get; } = new();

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
			NowPlayingTrailers.Clear();
			UpcomingTrailers.Clear();
			mediaLists = new List<MediaList>
			{
				new MediaList
				{
					Title = "Now playing trailers",
					Page = "NowPlayingTrailersPage",
					Container = NowPlayingTrailers,
					Items = tmdbService.NowPlayingMoviesTrailers
					//Action = () => tmdbService.GetNowPlayingTrailersAsync()
				},
				new MediaList
				{
					Title = "Upcoming trailers",
					Page = "UpcomingTrailersPage",
					Container = UpcomingTrailers,
                    Items = tmdbService.UpcomingMoviesTrailers
					//Action = () => tmdbService.GetUpcomingTrailersAsync()
				}
			};
            MovieListsToDisplay.AddRange(mediaLists);
            foreach (var list in MovieListsToDisplay)
                if (list.Items != null)
                    list.Container.AddRange(list.Items);
        }
		finally
		{
			IsBusy = false;
		}
	}
}