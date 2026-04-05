namespace Movieverse.Pages;

public partial class HistoryPage
{
    public HistoryPage(HistoryPageModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }

    protected override bool OnBackButtonPressed()
    {
        ((AppShell)App.Current.MainPage).SwitchtoTab(0);
        return true;
    }
}