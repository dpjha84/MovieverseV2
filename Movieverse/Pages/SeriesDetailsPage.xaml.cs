namespace Movieverse.Pages;

public partial class SeriesDetailsPage : EdgeToEdgePage
{
    public SeriesDetailsPage(SeriesDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}