namespace Movieverse.Pages;

public partial class SeriesDetailsPage
{
    public SeriesDetailsPage(SeriesDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}