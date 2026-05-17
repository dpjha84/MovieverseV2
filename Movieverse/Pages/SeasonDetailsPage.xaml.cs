namespace Movieverse.Pages;

public partial class SeasonDetailsPage : EdgeToEdgePage
{
    public SeasonDetailsPage(SeasonDetailsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}