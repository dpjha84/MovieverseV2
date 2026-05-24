namespace Movieverse.Pages;

public partial class AboutPage : ContentPage
{
    public AboutPage(SettingsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}