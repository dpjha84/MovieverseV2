namespace Movieverse.Pages;

public partial class MyListsPage
{
    public MyListsPage(MyListsPageModel viewModel)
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
