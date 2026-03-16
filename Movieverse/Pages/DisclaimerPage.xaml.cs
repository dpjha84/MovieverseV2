namespace Movieverse.Pages;

public partial class DisclaimerPage : ContentPage
{
    public DisclaimerPage()
    {
        InitializeComponent();
    }

    private async void Button_OnClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CustomizePreferencesPage), true);
    }
}