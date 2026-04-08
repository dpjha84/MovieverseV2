namespace Movieverse.Pages;

public partial class SeasonDetailsPage
{
    public SeasonDetailsPage(SeasonDetailsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}