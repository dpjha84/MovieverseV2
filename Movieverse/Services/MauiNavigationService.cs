namespace Movieverse.Services;

public interface INavigationService
{
    Task GoToAsync(string route, bool animate = true);
    Task InitializeMainApp();
    Task InitializeOnboarding();
}

public class MauiNavigationService : INavigationService
{
    public async Task GoToAsync(string route, bool animate = true)
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync(route, animate);
    }

    public async Task InitializeMainApp()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Application.Current.MainPage = new AppShell();
        });
    }

    public async Task InitializeOnboarding()
    {
        // Ensure this runs on the UI thread
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(async () => await InitializeOnboarding());
            return;
        }

        // Set Shell as the root
        Application.Current.MainPage = new AppShell();

        // Tiny delay to let Shell initialize its internal routes
        await Task.Delay(100);

        // Navigate to the Welcome route defined in AppShell.xaml
        await Shell.Current.GoToAsync(nameof(WelcomePage));
    }
}

