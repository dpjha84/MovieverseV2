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
    private bool _isNavigating = false;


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
        if (_isNavigating) return;
        _isNavigating = true;

        try
        {
            // 1. Kick off heavy data loading in the background (DO NOT AWAIT IT HERE)
            // This starts filling the CacheRepo/TMDB lists while the user is navigating.
            _ = Task.Run(async () =>
            {
                await _tmdbService.Init();
                await _storageService.Init();
            });

            // 2. Wait ONLY for the critical Settings (Language/Region)
            // This is fast (Disk I/O) and ensures the next page has the right context.
            await _settingsService.Initialization;

            var isLoggedIn = _authService.UserLoggedIn;

            // 3. Navigate Immediately
            if (isLoggedIn)
            {
                await _navigationService.InitializeMainApp();

                // Fire-and-forget these non-critical tasks
                _ = InAppReviewHelper.OnAppOpenedAsync(_reviewService);
            }
            else
            {
                await _navigationService.InitializeOnboarding();
            }
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            // Fallback navigation so user isn't stuck on a spinner forever
            await _navigationService.InitializeOnboarding();
        }
    }
}