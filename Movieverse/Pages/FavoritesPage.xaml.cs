namespace Movieverse.Pages;

public partial class FavoritesPage : ContentPage, IQueryAttributable
{
    private readonly FavoritesPageModel _viewModel;

    public FavoritesPage(FavoritesPageModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _viewModel.IsOnboarding = query.TryGetValue("onboarding", out var value)
            && string.Equals(Convert.ToString(value), "true", StringComparison.OrdinalIgnoreCase);
    }

    private async void Complete_OnClicked(object? sender, EventArgs e)
    {
        if (!_viewModel.CanComplete)
            return;

        if (!_viewModel.IsOnboarding)
        {
            await Shell.Current.GoToAsync("..", true);
            return;
        }

        var loginPage = App.ServiceProvider.GetRequiredService<LoginPage>();
        Application.Current.MainPage = new NavigationPage(loginPage);
    }

    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.IsOnboarding && !_viewModel.CanComplete)
            return true;

        return base.OnBackButtonPressed();
    }
}
