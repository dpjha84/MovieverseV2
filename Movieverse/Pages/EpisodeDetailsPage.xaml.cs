using AsyncAwaitBestPractices;
using Movieverse.PageModels;

namespace Movieverse.Pages;

public partial class EpisodeDetailsPage
{
    private readonly EpisodeDetailsPageModel _viewModel;

    public EpisodeDetailsPage(EpisodeDetailsPageModel viewModel)

    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    //protected override void OnAppearing()
    //{
    //	base.OnAppearing();
    //	//BtnBookmark.Source = StorageService.IsWatchlist(_viewModel.Media.Id) ? (Application.Current.RequestedTheme == AppTheme.Light ?
    //	//	"bookmark_filled_light" : "bookmark_filled_dark") : "bookmark";

    //	//BtnHistory.Source = StorageService.IsHistory(_viewModel.Media.Id) ? (Application.Current.RequestedTheme == AppTheme.Light ?
    //	//	"history_filled_light" : "history_filled_dark") : "history";
    //}

    private void BtnBookmark_OnClicked(object sender, EventArgs e)
    {
        //if (!StorageService.IsWatchlist(_viewModel.Media.Id))
        //{
        //	StorageService.AddToWatchList(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //	BtnBookmark.Source = Application.Current.RequestedTheme == AppTheme.Light ? "bookmark_filled_light" : "bookmark_filled_dark";
        //}
        //else
        //{
        //	StorageService.RemoveFromWatchList(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //	BtnBookmark.Source = "bookmark";
        //}
        //Globals.WatchlistReloadRequired = true;
    }

    private void BtnHistory_OnClicked(object sender, EventArgs e)
    {
        //if (!StorageService.IsHistory(_viewModel.Media.Id))
        //{
        //	StorageService.AddToHistory(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //	BtnHistory.Source = Application.Current.RequestedTheme == AppTheme.Light ? "history_filled_light" : "history_filled_dark";
        //}
        //else
        //{
        //	StorageService.RemoveFromHistory(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //	BtnHistory.Source = "history";
        //}
        //Globals.WatchlistReloadRequired = true;
    }

    private void Button_OnClicked(object sender, EventArgs e)
    {
        try
        {
            var uri = new Uri($"https://www.themoviedb.org/tv/{_viewModel.EpPageParams.SeriesId}/watch?locale={App.ServiceProvider.GetRequiredService<ISettingsService>().RegionCode}");
            Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred).SafeFireAndForget();
        }
        catch (Exception ex)
        {
            // An unexpected error occurred. No browser may be installed on the device.
        }
    }
}