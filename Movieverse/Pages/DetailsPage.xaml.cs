using AsyncAwaitBestPractices;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace Movieverse.Pages;

public partial class DetailsPage
{
    private readonly MonkeyDetailsViewModel _viewModel;

    public DetailsPage(MonkeyDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        //#if ANDROID
        //		Microsoft.Maui.ApplicationModel.Platform.CurrentActivity.Window.SetStatusBarColor(Android.Graphics.Color.OrangeRed);
        //#endif
        //BtnBookmark.Source = StorageService.IsWatchlist(_viewModel.Media.Id) ? (Application.Current.RequestedTheme == AppTheme.Light ?
        //		"bookmark_filled_light" : "bookmark_filled_dark") : "bookmark";

        //BtnHistory.Source = StorageService.IsHistory(_viewModel.Media.Id) ? (Application.Current.RequestedTheme == AppTheme.Light ?
        //	"history_filled_light" : "history_filled_dark") : "history";

        //LblImdb.Text = _viewModel.Media.ImdbRating;
        //LblTmdb.Text = _viewModel.Media.TmdbRating;
    }

    private void BtnBookmark_OnClicked(object sender, EventArgs e)
    {
        //if (!StorageService.IsWatchlist(_viewModel.Media.Id))
        //{
        //	StorageService.AddToWatchList(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //          BtnBookmark.Source = Application.Current.RequestedTheme == AppTheme.Light ? "bookmark_filled_light" : "bookmark_filled_dark";
        //          ShowSnackBar($"'{_viewModel.Media.Name}' added to watchlist");
        //}
        //else
        //{
        //          StorageService.RemoveFromWatchList(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //          BtnBookmark.Source = "bookmark";
        //          ShowSnackBar($"'{_viewModel.Media.Name}' removed from watchlist");
        //}
        //Globals.WatchlistReloadRequired = true;
    }

    private void BtnHistory_OnClicked(object sender, EventArgs e)
    {
        //if (!StorageService.IsHistory(_viewModel.Media.Id))
        //{
        //	StorageService.AddToHistory(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //	BtnHistory.Source = Application.Current.RequestedTheme == AppTheme.Light ? "history_filled_light" : "history_filled_dark";
        //	ShowSnackBar($"'{_viewModel.Media.Name}' added to history");
        //}
        //else
        //{
        //	StorageService.RemoveFromHistory(_viewModel.ToWatchableVisualMedia(_viewModel.Media));
        //	BtnHistory.Source = "history";
        //	ShowSnackBar($"'{_viewModel.Media.Name}' removed from history");
        //}
        //Globals.WatchlistReloadRequired = true;
    }

    private void ShowSnackBar(string message)
    {
        var cancellationTokenSource = new CancellationTokenSource();

        var snackbarOptions = new SnackbarOptions
        {
            BackgroundColor = Application.Current.RequestedTheme == AppTheme.Light
                ? GetResource("LightThemeShade") as Color
                : GetResource("DarkThemeShade") as Color,

            TextColor = Application.Current.RequestedTheme == AppTheme.Light
                ? GetResource("LabelText") as Color
                : GetResource("LabelTextDark") as Color,

            ActionButtonTextColor = Application.Current.RequestedTheme == AppTheme.Light
                ? GetResource("Primary") as Color
                : GetResource("PrimaryDark") as Color,
            CornerRadius = new CornerRadius(30)
        };

        //var snackBar = Snackbar.Make(message, actionButtonText: "See List",
        //    action: async () => { await Shell.Current.GoToAsync(nameof(WatchlistPage)); },
        //    visualOptions: snackbarOptions);

        //snackBar.Show(cancellationTokenSource.Token);
    }

    protected object GetResource(string v)
    {
        var hasValue = Application.Current.Resources.TryGetValue(v, out var primaryColor);
        return primaryColor;
    }

    private void BtnTmdb_OnClicked(object sender, EventArgs e)
    {
        OpenUrlAsync($"https://www.themoviedb.org/movie/{_viewModel.Media.Id}").SafeFireAndForget();
    }

    private void BtnImdb_OnClicked(object sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_viewModel.Media.ImdbId))
            OpenUrlAsync($"https://www.imdb.com/title/{_viewModel.Media.ImdbId}").SafeFireAndForget();
    }

    private async Task OpenUrlAsync(string url)
    {
        try
        {
            var uri = new Uri(url);
            await Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            // An unexpected error occurred. No browser may be installed on the device.
        }
    }

    private void Button_OnClicked(object sender, EventArgs e)
    {
        OpenUrlAsync($"https://www.themoviedb.org/movie/{_viewModel.Media.Id}/watch?locale={Globals.Reg}")
            .SafeFireAndForget();
    }

    //private void ImageButton_Clicked(object sender, EventArgs e)
    //{
    //    if(!string.IsNullOrWhiteSpace(_viewModel.WatchProviderLink))
    //        OpenUrlAsync($"{_viewModel.WatchProviderLink}").SafeFireAndForget();
    //}
}