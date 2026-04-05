namespace Movieverse.Pages;

public partial class CastDetailsPage
{
    public CastDetailsPage(CastDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}