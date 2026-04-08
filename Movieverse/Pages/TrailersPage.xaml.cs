namespace Movieverse.Pages;

public partial class TrailersPage
{
    private readonly TrailersPageModel _viewModel;

    public TrailersPage(TrailersPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override bool OnBackButtonPressed()
    {
        ((AppShell)App.Current.MainPage).SwitchtoTab(0);
        return true;
    }

    // protected override async void OnAppearing()
    // {
    //     try
    //     {
    //         base.OnAppearing();
    //         await _viewModel.InitAsync();
    //     }
    //     catch (Exception e)
    //     {
    //         Console.WriteLine(e);
    //     }
    // }
}