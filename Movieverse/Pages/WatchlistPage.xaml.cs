using AsyncAwaitBestPractices;

namespace Movieverse.Pages;

public partial class WatchlistPage
{
    private readonly WatchlistPageModel _viewModel;

    public WatchlistPage(WatchlistPageModel viewModel)
    {
        InitializeComponent();

        BindingContext = _viewModel = viewModel;
    }

    //protected override async void OnAppearing()
    //{
    //    base.OnAppearing();
    //    if (!Globals.WatchlistReloadRequired) return;

    //    await _viewModel.InitAsync();
    //    Globals.WatchlistReloadRequired = false;
    //}

    protected override bool OnBackButtonPressed()
    {
	    ((AppShell)App.Current.MainPage).SwitchtoTab(0);
		return true;
    }

	private async Task GoToMainPageAsync()
	{
		await Shell.Current.Navigation.PopToRootAsync(true);
		await Shell.Current.GoToAsync(nameof(MainPage), true);
	}
}