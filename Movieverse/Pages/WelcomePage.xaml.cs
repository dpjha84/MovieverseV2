using AsyncAwaitBestPractices;
using Movieverse.Caching;

namespace Movieverse.Pages;

public partial class WelcomePage : ContentPage
{
    private IntroScreenViewModel vm;

    public WelcomePage(IntroScreenViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = vm = viewModel;
    }

    private async void Button_OnClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(DisclaimerPage), true);
    }
}