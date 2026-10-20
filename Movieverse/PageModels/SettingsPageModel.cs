using CommunityToolkit.Maui.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Messages;
using Movieverse.Models;
using System.Collections.ObjectModel;

namespace Movieverse.PageModels;

public partial class SettingsItem : ObservableObject
{
    [ObservableProperty] private string _image = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _value = string.Empty;
    [ObservableProperty] private bool _enabled;
}

public partial class SettingsPageModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IInAppReviewService _reviewService;
    private readonly ISettingsService _settingsService;
    private readonly TmdbService _tmdbService;
    private bool _isSigningIn = false;

    [ObservableProperty] private string _userName = "Guest";
    [ObservableProperty] private string _userImageUrl = "user.jpg";
    [ObservableProperty] private string _loginText = "Sign-in with Google";
    [ObservableProperty] private string _loginDescription = "Log in to synchronize your data";
    [ObservableProperty] private string _appName = AppInfo.Current.Name;
    [ObservableProperty] private string _appVersion = AppInfo.Current.VersionString;

    public ObservableCollection<SettingsItem> Settings { get; set; } = new();
    public ObservableCollection<Country> Countries { get; set; } = new();
    public ObservableCollection<Language> Languages { get; set; } = new();
    public ObservableRangeCollection<ImageQuality> ImageQualities { get; set; } = new();

    public SettingsPageModel(TmdbService tmdbService, IAuthService authService, IInAppReviewService reviewService, ISettingsService settingsService)
    {
        _tmdbService = tmdbService;
        _authService = authService;
        _reviewService = reviewService;
        _settingsService = settingsService;

        // Register once in constructor — not on every LoadData() call to avoid duplicate handlers
        WeakReferenceMessenger.Default.SafeRegister<ChangeLanguageMessage>(this, (_, m) => ChangeLanguage(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ChangeRegionMessage>(this, (_, m) => ChangeRegion(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ImageQualityChangedMessage>(this, (_, m) => ChangeImageQuality(m.Value));
    }

    [RelayCommand]
    private async Task Back()
    {
        await Shell.Current.GoToAsync("..", true);
    }

    [RelayCommand]
    private async Task Appearing()
    {
        if (_authService.CanWrite)
        {
            UserName = _authService.UserName;
            LoginDescription = string.Empty;
            UserImageUrl = _authService.PhotoUrl;
            LoginText = "View Profile";
        }
        else
        {
            UserName = "Guest";
            LoginDescription = "Log in to synchronize your data";
            UserImageUrl = "user";
            LoginText = "Sign-in with Google";
        }

        LoadData();
    }

    private void LoadData()
    {
        Settings.Clear();
        Countries.Clear();
        Languages.Clear();
        ImageQualities.Clear();

        Settings.Add(new SettingsItem { Name = "Movie Language Preference", Value = _settingsService.Language });
        Settings.Add(new SettingsItem { Name = "Region", Value = _settingsService.Region });
        Settings.Add(new SettingsItem { Name = "Image Quality", Value = _settingsService.ImageQuality });
        Settings.Add(new SettingsItem { Name = "Rate us on Play Store" });
        Settings.Add(new SettingsItem { Name = "Share the App" });
        Settings.Add(new SettingsItem { Name = "Join Reddit Community" });
        Settings.Add(new SettingsItem { Name = "About" });

        foreach (var language in AppConstants.LanguageMap.Keys.OrderBy(x => x))
            Languages.Add(new Language { Name = language, Selected = _settingsService.Language == language });

        foreach (var region in AppConstants.CountryMap.Keys.OrderBy(x => x))
            Countries.Add(new Country { Name = region, Selected = _settingsService.Region == region });

        foreach (var q in new[] { "High", "Medium", "Low" })
            ImageQualities.Add(new ImageQuality { Name = q, Selected = _settingsService.ImageQuality == q });
    }

    public void ChangeLanguage(string message)
    {
        if(message == Settings[0].Value) return; // No change, so skip
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Language changed from {Settings[0].Value} to {message}"));

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Settings[0] = new SettingsItem { Name = "Movie Language Preference", Value = message };
            _tmdbService?.ResetInitialization();
        });
    }

    public void ChangeRegion(string message)
    {
        if (message == Settings[1].Value) return; // No change, so skip
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Country changed from {Settings[1].Value} to {message}"));

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Settings[1] = new SettingsItem { Name = "Region", Value = message };
            _tmdbService?.ResetInitialization();
        });
    }

    public void ChangeImageQuality(string message)
    {
        if (message == Settings[2].Value) return; // No change, so skip
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Image quality changed from {Settings[2].Value} to {message}"));

        MainThread.BeginInvokeOnMainThread(() =>
        {
            Settings[2] = new SettingsItem { Name = "Image Quality", Value = message };
            _tmdbService?.ResetInitialization();
        });
    }

    [RelayCommand]
    private async Task SignInWithGoogle()
    {
        // Guard against rapid/duplicate taps
        if (_isSigningIn) return;
        _isSigningIn = true;

        try
        {
            if (_authService.CanWrite)
            {
                await Shell.Current.GoToAsync(nameof(ProfilePage), true);
                return;
            }

            var user = await _authService.LoginWithGoogleAsync();

            if (user != null)
            {
                await _settingsService.Initialization;
                App.ServiceProvider.GetRequiredService<StorageService>().ResetInitialization();
                _settingsService.LastLoginTime = DateTime.Now;
                UserName = user.DisplayName;
                LoginDescription = string.Empty;
                UserImageUrl = user.PhotoUrl;
                LoginText = "View Profile";
            }
            else
            {
                // User cancelled the Google sign-in sheet — no error needed
            }
        }
        catch (Exception ex)
        {
            await App.Current.MainPage.DisplayAlertAsync(
                "Sign-in Failed",
                "Something went wrong. Please check your connection and try again.",
                "OK");

            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
        }
        finally
        {
            _isSigningIn = false;
        }
    }

    [RelayCommand]
    private async Task OnItemSelected(SettingsItem item)
    {
        switch (item.Name)
        {
            case "Movie Language Preference":
                await Shell.Current.CurrentPage.ShowPopupAsync(new LanguagePopup(this, _settingsService));
                break;
            case "Region":
                await Shell.Current.CurrentPage.ShowPopupAsync(new CountryPopup(this, _settingsService));
                break;
            case "Image Quality":
                await Shell.Current.CurrentPage.ShowPopupAsync(new ImageQualityPopup(this, _settingsService));
                break;
            case "Rate us on Play Store":
                await _reviewService.OpenPlayStoreRatingAsync();
                break;

            case "Share the App":
                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Uri = $"https://play.google.com/store/apps/details?id={AppInfo.PackageName}",
                    Title = "Check out Movieverse!",
                    Text = "Hey! I'm using Movieverse to track my movies and series. Check it out on the Play Store:"
                });
                break;

            case "Join Reddit Community":
                await Browser.Default.OpenAsync($"https://www.reddit.com/r/MovieverseApp/", BrowserLaunchMode.SystemPreferred);
                break;

            case "About":
                await Shell.Current.GoToAsync(nameof(AboutPage));
                break;
        }
    }
}