namespace Movieverse.Pages;

public partial class EpisodeDetailsPage
{
    private readonly EpisodeDetailsPageModel _viewModel;

    public EpisodeDetailsPage(EpisodeDetailsPageModel viewModel)

    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    private void Button_OnClicked(object sender, EventArgs e)
    {
        try
        {
            var uri = new Uri($"https://www.themoviedb.org/tv/{_viewModel.EpPageParams.SeriesId}/watch?locale={App.ServiceProvider.GetRequiredService<ISettingsService>().RegionCode}");
            Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception)
        {
            // An unexpected error occurred. No browser may be installed on the device.
        }
    }
}