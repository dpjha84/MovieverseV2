namespace Movieverse.Pages;

public partial class EpisodeDetailsPage
{
    public EpisodeDetailsPage(EpisodeDetailsPageModel viewModel)

    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}