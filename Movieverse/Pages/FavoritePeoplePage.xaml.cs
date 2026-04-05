namespace Movieverse.Pages;

public partial class FavoritePeoplePage
{
    public FavoritePeoplePage(FavoritePeoplePageModel viewModel)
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