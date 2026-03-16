using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse;
using System.Diagnostics;

namespace Movieverse.PageModels;

public partial class LoadingPageModel : ObservableObject
{
    private readonly TmdbService _tmdbService;
    private readonly StorageService _storageService;

    public LoadingPageModel(TmdbService tmdb, StorageService ss)
    {       
        _tmdbService = tmdb;
        _storageService = ss;
    }

    [RelayCommand]
    private async Task Appearing()
    {
        // 1. Give the UI a frame to settle
        await Task.Delay(100);

        try
        {
            // 2. Parallel Init
            await Task.WhenAll(_tmdbService.Init(), _storageService.Init());

            var currentUser = Plugin.Firebase.Auth.CrossFirebaseAuth.Current.CurrentUser;

            // 3. Perform the swap on the MainThread
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (currentUser != null)
                {
                    Globals.LastLoginTime = DateTime.Now;
                    Application.Current.MainPage = new AppShell();
                }
                else
                {
                    // CRITICAL: Ensure LoginPage is registered in MauiProgram.cs
                    var loginPage = App.ServiceProvider.GetService<LoginPage>();
                    Application.Current.MainPage = new NavigationPage(loginPage);
                }
            });
        }
        catch (Exception ex)
        {
            // Log the real error to Sentry or Debug
            Debug.WriteLine($"Startup Crash: {ex.Message}");
        }
    }

}

