using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Movieverse.PageModels;

public partial class LoginPageModel : ObservableObject
{
    private readonly IAuthService _googleService;
    private readonly ISettingsService _settingsService;
    public bool IsNotBusy => !IsBusy;
    private bool _isSigningIn = false;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public LoginPageModel(IAuthService google, ISettingsService settingsService)
    {
        _googleService = google;
        _settingsService = settingsService;
    }

    [RelayCommand]
    private async Task SignInWithGoogle()
    {
        if (_isSigningIn) return; // guard against rapid clicks
        _isSigningIn = true;
        IsBusy = true;

        try
        {
            var user = await _googleService.LoginWithGoogleAsync();
            if (user != null)
            {
                SentryHelper.Send(() => SentrySdk.CaptureMessage($"Google Sign-In succeeded. User: {user.Email}"));
                EnterApp();
                SentryHelper.Send(() => SentrySdk.CaptureMessage($"App home page loaded. User: {user.Email}"));
            }
            else
            {
                SentryHelper.Send(() => SentrySdk.CaptureMessage($"Google Sign-In failed. User is null", SentryLevel.Error));
                await Application.Current.MainPage.DisplayAlertAsync(
                    "Sign-in Failed",
                    "We couldn't sign you in with Google. Please try again.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            // Log the exception or show an error message to the user
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"Google Sign-In failed: {ex}", SentryLevel.Error));
            await App.Current.MainPage.DisplayAlertAsync(
            "Sign-in Failed",
            "Something went wrong. Please check your connection and try again.",
            "OK");
        }
        finally
        {
            IsBusy = false;
            _isSigningIn = false;
        }
    }

    [RelayCommand]
    private async Task ContinueAsGuest()
    {
        IsBusy = true;
        // Firebase Anonymous login treats them as a real user with a unique UID
        await _googleService.LoginAsGuestAsync();
        EnterApp();
        IsBusy = false;
    }

    private void EnterApp()
    {
        _settingsService.LastLoginTime = DateTime.Now;
        Application.Current.MainPage = new AppShell();
        App.ServiceProvider.GetRequiredService<StorageService>()?.ResetInitialization();
    }
}

