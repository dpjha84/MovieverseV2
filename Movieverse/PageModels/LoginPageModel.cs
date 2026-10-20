using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Plugin.Firebase.Core.Exceptions;

namespace Movieverse.PageModels;

public partial class LoginPageModel : ObservableObject
{
    private readonly IAuthService _googleService;
    private readonly ISettingsService _settingsService;
    private readonly INavigationService _navigationService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    public LoginPageModel(
        IAuthService google,
        ISettingsService settingsService,
        INavigationService navigationService)
    {
        _googleService = google;
        _settingsService = settingsService;
        _navigationService = navigationService;
    }

    [RelayCommand]
    private async Task SignInWithGoogle()
    {
        if (IsBusy) return; // Guard against rapid clicks
        IsBusy = true;

        try
        {
            // Ensure settings are loaded from disk before proceeding
            await _settingsService.Initialization;

            var user = await _googleService.LoginWithGoogleAsync();

            if (user != null)
            {
                SentryHelper.Send(() => SentrySdk.CaptureMessage($"Google Sign-In succeeded. User: {user.Email}"));
                await EnterApp();
            }
            else
            {
                return;
            }
        }
        catch (FirebaseAuthException ex) when (ex.Message.Contains("12500"))
        {
            SentryHelper.Send(() => SentrySdk.CaptureMessage("Google Sign-in is not supported on emulators or custom ROMs. Please use a real device."));
            await Shell.Current.DisplayAlertAsync(
                "Sign-in Failed",
                "Google Sign-in is not supported on emulators or custom ROMs. Please use a real device.",
                "OK");
        }
        catch (FirebaseAuthException ex) when (ex.Message.Contains("12501"))
        {
            SentryHelper.Send(() => SentrySdk.CaptureMessage("User cancelled the sign-in — not an error, do nothing"));
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));

            await Application.Current.MainPage.DisplayAlertAsync(
                "Sign-in Failed",
                "Something went wrong. Please check your connection and try again.",
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ContinueAsGuest()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            await _settingsService.Initialization;
            await _googleService.LoginAsGuestAsync();
            await EnterApp();
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Application.Current.MainPage.DisplayAlertAsync(
                "Guest mode unavailable",
                "Could not start guest mode. Please check your connection and try again.",
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task EnterApp()
    {
        // 1. Update local state
        _settingsService.LastLoginTime = DateTime.Now;

        // 2. Reset storage to clear any previous user data context
        // Using ServiceProvider as a fallback, but constructor injection is preferred
        var storage = App.ServiceProvider.GetRequiredService<StorageService>();
        storage?.ResetInitialization();

        // 3. Use the Navigation Service to swap the MainPage
        // This ensures the AppShell is resolved via DI properly
        await _navigationService.InitializeMainApp();

        SentryHelper.Send(() => SentrySdk.CaptureMessage("App MainApp initialized."));
    }
}
