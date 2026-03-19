using Movieverse.Caching;

namespace Movieverse.Pages;

public partial class CustomizePreferencesPage : ContentPage
{
    public CustomizePreferencesPage(PreferencesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void Button_OnClicked(object? sender, EventArgs e)
    {
        //LocalCache.Instance.Set("welcomePageSeen", "true");
        //await Shell.Current.Navigation.PopToRootAsync(true);
        //await Shell.Current.GoToAsync(nameof(MainPage), true);

        var loginPage = App.ServiceProvider.GetService<LoginPage>();
        Application.Current.MainPage = new NavigationPage(loginPage);
    }
}