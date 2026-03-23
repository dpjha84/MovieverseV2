using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Movieverse.PageModels;

public partial class LoadingPageModel : ObservableObject
{
    private readonly TmdbService _tmdbService;
    private readonly StorageService _storageService;
    private readonly INavigationService _navigationService;
    private readonly IAuthService _authService; // Wrap Firebase Auth for testing
    private readonly IInAppReviewService _reviewService;
    private readonly ISettingsService _settingsService;

    public LoadingPageModel(
        TmdbService tmdb,
        StorageService ss,
        INavigationService nav,
        IAuthService auth,
        IInAppReviewService reviewService,
        ISettingsService settingsService)
    {
        _tmdbService = tmdb;
        _storageService = ss;
        _navigationService = nav;
        _authService = auth;
        _reviewService = reviewService;
        _settingsService = settingsService;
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
                // Only attempt network-dependent initialization when connectivity is available.
                // If there is no network, skip TmdbService.Init() so the 12 parallel API
                // calls are never fired and the app can still navigate to cached/empty state.
                if (Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
                {
                    await _tmdbService.Init().ConfigureAwait(false);
                }
                await _storageService.Init().ConfigureAwait(false);
            }).ConfigureAwait(false);

            var isLoggedIn = _authService.UserLoggedIn;

            // Switch back to UI thread ONLY for the navigation swap
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    if (isLoggedIn)
                    {
                        _settingsService.LastLoginTime = DateTime.Now;
                        await _navigationService.InitializeMainApp();
                        await InAppReviewHelper.OnAppOpenedAsync(_reviewService);
                    }
                    else
                    {
                        await _navigationService.InitializeOnboarding();
                    }
                }
                catch (Exception navEx)
                {
                    SentryHelper.Send(() => SentrySdk.CaptureMessage($"Navigation Failure: {navEx}", SentryLevel.Error));
                }
            });
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"App startup failure: {ex}", SentryLevel.Error));
        }
    }
}