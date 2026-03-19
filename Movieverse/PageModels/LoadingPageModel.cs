using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse;
using Plugin.Firebase.Auth;
using System.Diagnostics;

namespace Movieverse.PageModels;

public interface IAuthService
{
    bool IsUserLoggedIn();
    string? GetCurrentUserId();
    Task Logout();
}

public class FirebaseAuthService : IAuthService
{
    public bool IsUserLoggedIn()
        => CrossFirebaseAuth.Current.CurrentUser != null;

    public string? GetCurrentUserId()
        => CrossFirebaseAuth.Current.CurrentUser?.Uid;

    public async Task Logout()
        => await CrossFirebaseAuth.Current.SignOutAsync();
}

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



public partial class LoadingPageModel : ObservableObject
{
    private readonly TmdbService _tmdbService;
    private readonly StorageService _storageService;
    private readonly INavigationService _navigationService;
    private readonly IAuthService _authService; // Wrap Firebase Auth for testing

    public LoadingPageModel(
        TmdbService tmdb,
        StorageService ss,
        INavigationService nav,
        IAuthService auth)
    {
        _tmdbService = tmdb;
        _storageService = ss;
        _navigationService = nav;
        _authService = auth;
    }

    [RelayCommand]
    private async Task Appearing()
    {
        await Task.Delay(200); // Give the UI time to render the loading spinner

        try
        {
            // Force heavy initialization to a background thread
            await Task.Run(async () =>
            {
                await _tmdbService.Init().ConfigureAwait(false);
                await _storageService.Init().ConfigureAwait(false);
            }).ConfigureAwait(false);

            var isLoggedIn = _authService.IsUserLoggedIn();

            // Switch back to UI thread ONLY for the navigation swap
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    if (isLoggedIn)
                    {
                        Globals.LastLoginTime = DateTime.Now;
                        await _navigationService.InitializeMainApp();
                    }
                    else
                    {
                        await _navigationService.InitializeOnboarding();
                    }
                }
                catch (Exception navEx)
                {
                    Debug.WriteLine($"Navigation Failure: {navEx}");
                }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Startup Error: {ex.Message}");
        }
    }
}

