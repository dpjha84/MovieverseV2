using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Maui.Platform;

namespace Movieverse.Pages;

public partial class SearchPage : ContentPage
{
    private readonly SearchViewModel _viewModel;
    private bool _isNavigatingToDetail;

    public SearchPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        WeakReferenceMessenger.Default.Register<DismissKeyboardMessage>(this, async (r, m) =>
        {
            if (txtSearch.IsSoftInputShowing())
                await txtSearch.HideSoftInputAsync(CancellationToken.None);
        });

        WeakReferenceMessenger.Default.Register<NavigatingToDetailMessage>(this, (r, m) =>
        {
            _isNavigatingToDetail = true;
        });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_isNavigatingToDetail)
        {
            _isNavigatingToDetail = false;
            return;
        }

        txtSearch.Text = string.Empty;
        _viewModel.ResetSearch();

        txtSearch.IsEnabled = false;
        await Task.Delay(50);
        txtSearch.IsEnabled = true;
        txtSearch.Focus();
        await Task.Delay(50);
#if ANDROID
        if (Platform.CurrentActivity?.CurrentFocus != null)
            Platform.CurrentActivity.ShowKeyboard(Platform.CurrentActivity.CurrentFocus);
#endif
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
    }

    private void SearchBar_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        CvSearchedData.IsVisible = !string.IsNullOrWhiteSpace(txtSearch.Text);
    }

    private void Button_OnClicked(object sender, EventArgs e)
    {
        _viewModel.SearchHistory.Clear();
    }

    protected override bool OnBackButtonPressed()
    {
        ((AppShell)App.Current.MainPage).SwitchtoTab(0);
        return true;
    }
}