using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Movieverse.PageModels;

public partial class LoginPageModel : ObservableObject
{
    private readonly IGoogleAuthService _googleService;
    public bool IsNotBusy => !IsBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public LoginPageModel(IGoogleAuthService google)
    {
        _googleService = google;
    }

    [RelayCommand]
    private async Task SignInWithGoogle()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var user = await _googleService.LoginWithGoogleAsync();
            if (user != null) EnterApp();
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
            // Firebase Anonymous login treats them as a real user with a unique UID
            await _googleService.LoginAsGuestAsync();
            EnterApp();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void EnterApp()
    {
        if (Application.Current.MainPage is AppShell) return;
        Globals.LastLoginTime = DateTime.Now;
        Application.Current.MainPage = new AppShell();
    }
}

