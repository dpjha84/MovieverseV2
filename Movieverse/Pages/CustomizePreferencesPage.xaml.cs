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
        var loginPage = App.ServiceProvider.GetService<LoginPage>();
        Application.Current.MainPage = new NavigationPage(loginPage);
    }
}