using Microsoft.Maui.Platform;

namespace Movieverse.Pages;

public partial class SearchPage : ContentPage
{
    SearchViewModel _viewModel;
    public SearchPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        //BtnSearchistory.IsVisible = StorageService.SearchHistoryExists();
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        //ApplyStatusBarInset();

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await Task.Delay(150);
            txtSearch.Focus();
        });
    }

    private void ApplyStatusBarInset()
    {
#if ANDROID
        try
        {
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            if (activity?.Window == null) return;

            var insets = AndroidX.Core.View.ViewCompat.GetRootWindowInsets(
                activity.Window.DecorView);
            if (insets == null) return;

            var density = activity.Resources?.DisplayMetrics?.Density ?? 1.0f;
            var statusBarDp = insets
                .GetInsets(AndroidX.Core.View.WindowInsetsCompat.Type.StatusBars()).Top
                / density;

            // Push content below status bar via spacer row
            StatusBarSpacer.HeightRequest = statusBarDp;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SearchPage] Inset error: {ex.Message}");
        }
#endif
    }

    //    protected override async void OnAppearing()
    //    {
    //        base.OnAppearing();
    //        txtSearch.IsEnabled = false;
    //        await Task.Delay(50);
    //        txtSearch.IsEnabled = true;
    //        txtSearch.Focus();
    //        await Task.Delay(50);
    //#if ANDROID
    //        if (Platform.CurrentActivity?.CurrentFocus != null)
    //            Platform.CurrentActivity.ShowKeyboard(Platform.CurrentActivity.CurrentFocus);
    //#endif
    //    }

    private void SearchBar_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtSearch.Text))
        {
            CvSearchHistory.IsVisible = true;
            //lblRecent.IsVisible = true;
            //BtnSearchistory.IsVisible = true;
            CvSearchedData.IsVisible = false;
        }
        else
        {
            CvSearchHistory.IsVisible = false;
            //lblRecent.IsVisible = false;
            //BtnSearchistory.IsVisible = false;
            CvSearchedData.IsVisible = true;
        }
    }

    private void Button_OnClicked(object sender, EventArgs e)
    {
        _viewModel.SearchHistory.Clear();
    }
}