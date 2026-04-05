namespace Movieverse.Pages;

public partial class WelcomePage : ContentPage
{
    public WelcomePage(IntroScreenViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void Button_OnClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(DisclaimerPage), true);
    }
}