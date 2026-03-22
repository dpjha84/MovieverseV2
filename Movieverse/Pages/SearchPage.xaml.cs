using Microsoft.Maui.Platform;
using Movieverse.PageModels;

namespace Movieverse.Pages;

public partial class SearchPage : ContentPage
{
    public SearchPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        BtnSearchistory.IsVisible = StorageService.SearchHistoryExists();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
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

    //	protected override void OnNavigatedTo(NavigatedToEventArgs args)
    //	{
    //		CvSearchHistory.Focus();
    //#if ANDROID
    //		if (Platform.CurrentActivity?.CurrentFocus != null)
    //			Platform.CurrentActivity.HideKeyboard(Platform.CurrentActivity.CurrentFocus);
    //#endif
    //		base.OnNavigatedTo(args);
    //	}

    private void SearchBar_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtSearch.Text))
        {
            CvSearchHistory.IsVisible = true;
            lblRecent.IsVisible = true;
            BtnSearchistory.IsVisible = true;
            CvSearchedData.IsVisible = false;
        }
        else
        {
            CvSearchHistory.IsVisible = false;
            lblRecent.IsVisible = false;
            BtnSearchistory.IsVisible = false;
            CvSearchedData.IsVisible = true;
        }
    }

    private void Button_OnClicked(object sender, EventArgs e)
    {
        //App.ServiceProvider.GetRequiredService<StorageService>()?.ClearSearchHistory();
    }
}