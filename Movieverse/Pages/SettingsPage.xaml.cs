using AsyncAwaitBestPractices;

namespace Movieverse.Pages;

public partial class SettingsPage
{
    public SettingsPage(SettingsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
	    base.OnNavigatedFrom(args);
    }

	protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
	    base.OnNavigatedTo(args);
    }

    protected override bool OnBackButtonPressed()
	{
		((AppShell)App.Current.MainPage).SwitchtoTab(0);
		//MainThread.BeginInvokeOnMainThread(async () =>
		//	await GoToMainPageAsync());
		//GoToMainPageAsync().ConfigureAwait(false).GetAwaiter().GetResult();
		return true;
	}

	//private async Task GoToMainPageAsync()
	//{
	//	await Shell.Current.Navigation.PopToRootAsync(true);
	//	await Shell.Current.GoToAsync(nameof(MainPage), true);
	//	((AppShell)App.Current.MainPage).SwitchtoTab(0);
	//}
}