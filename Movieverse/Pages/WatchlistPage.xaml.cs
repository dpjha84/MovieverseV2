namespace Movieverse.Pages;

public partial class WatchlistPage
{
    private readonly WatchlistPageModel _viewModel;

    public WatchlistPage(WatchlistPageModel viewModel)
    {
        InitializeComponent();

        BindingContext = _viewModel = viewModel;
    }

    protected override bool OnBackButtonPressed()
    {
        ((AppShell)App.Current.MainPage).SwitchtoTab(0);
        return true;
    }
}