namespace Movieverse.Pages;

public partial class LoadingPage : ContentPage
{
    public LoadingPage(LoadingPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}