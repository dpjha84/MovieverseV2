namespace Movieverse.Pages;

public partial class EpisodeDetailsPage : EdgeToEdgePage
{
    public EpisodeDetailsPage(EpisodeDetailsPageModel viewModel)

    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}