namespace Movieverse.Pages;

public partial class CustomizePreferencesPage : ContentPage
{
    private readonly Movieverse.Caching.ILocalCache _localCache;

    public CustomizePreferencesPage(
        PreferencesViewModel viewModel,
        Movieverse.Caching.ILocalCache localCache)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _localCache = localCache;
    }

    private async void Button_OnClicked(object? sender, EventArgs e)
    {
        if (await _localCache.GetAsync("welcomePageSeen") == "true")
        {
            await Shell.Current.GoToAsync("..", true);
            return;
        }

        await Shell.Current.GoToAsync($"{nameof(FavoritesPage)}?onboarding=true", true);
    }

    private async void OpenFavorites_OnClicked(object? sender, EventArgs e)
    {
        var isOnboarding = await _localCache.GetAsync("welcomePageSeen") != "true";
        var route = isOnboarding ? $"{nameof(FavoritesPage)}?onboarding=true" : nameof(FavoritesPage);
        await Shell.Current.GoToAsync(route, true);
    }
}