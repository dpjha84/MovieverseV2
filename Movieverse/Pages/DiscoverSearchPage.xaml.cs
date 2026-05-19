using Microsoft.Maui.Platform;

namespace Movieverse.Pages;

public partial class DiscoverSearchPage : ContentPage
{
    private readonly DiscoverSearchViewModel _viewModel;

    public DiscoverSearchPage(DiscoverSearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ApplyStatusBarInset();

        // Do NOT auto-focus the search bar — browse-first pattern.
        // User taps the search bar intentionally when they want to type.
        if (!_viewModel.HasLoadedInitialData)
            _viewModel.LoadInitialDataCommand.Execute(null);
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

            StatusBarSpacer.HeightRequest = statusBarDp;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DiscoverSearchPage] Inset error: {ex.Message}");
        }
#endif
    }

    // Search bar focused — switch to search mode
    private void SearchBar_OnFocused(object sender, FocusEventArgs e)
    {
        _viewModel.IsSearchActive = true;
    }

    // Search bar unfocused — only leave search mode if text is blank
    private void SearchBar_OnUnfocused(object sender, FocusEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtSearch.Text))
            _viewModel.IsSearchActive = false;
    }

    private void SearchBar_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var hasText = !string.IsNullOrWhiteSpace(TxtSearch.Text);
        _viewModel.HasTypedText = hasText;

        // Show/hide recent history vs live results
        CvSearchHistory.IsVisible = !hasText;
        CvSearchedData.IsVisible = hasText;
    }

    private void CancelSearch_OnClicked(object sender, EventArgs e)
    {
        TxtSearch.Text = string.Empty;
        TxtSearch.Unfocus();

#if ANDROID
        try
        {
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            if (activity?.CurrentFocus != null)
                activity.HideKeyboard(activity.CurrentFocus);
        }
        catch { /* ignore */ }
#endif

        _viewModel.IsSearchActive = false;
        _viewModel.CancelSearchCommand.Execute(null);
    }

    private void ClearHistory_OnClicked(object sender, EventArgs e)
    {
        _viewModel.SearchHistory.Clear();
    }
}
