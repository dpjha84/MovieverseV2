namespace Movieverse.Pages;

public partial class DetailsPage : EdgeToEdgePage
{
    public DetailsPage(MonkeyDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}