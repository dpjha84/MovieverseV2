using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mopups.Services;
using Movieverse.Caching;
using Plugin.Firebase.Auth;
using System.Collections.ObjectModel;
using Country = Movieverse.Pages.Country;
using Language = Movieverse.Pages.Language;
//using TraktNet;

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
    private readonly IGoogleAuthService _googleService;

    [ObservableProperty] private string _userName = "Guest";
    [ObservableProperty] private string _userImageUrl = "user.jpg";
    [ObservableProperty] private string _loginText = "Sign-in with Google";
    [ObservableProperty] private string _loginDescription = "Log in to synchronize your data";

    [ObservableProperty] private string _appName = AppInfo.Current.Name;

    [ObservableProperty] private string _appVersion = AppInfo.Current.VersionString;

    [ObservableProperty] private string authorizationUrl;

    [ObservableProperty] private string authPin;

    //private TraktClient client;

    [ObservableProperty] private bool traktConnected;

    [ObservableProperty] private string traktUserImage;

    [ObservableProperty] private string traktUserName;

    public SettingsPageModel(StorageService storageService, TmdbService tmdbService, IGoogleAuthService googleService)
    {
        TraktUserName = LocalCache.Instance.Get("traktUserName");
        TraktUserImage = LocalCache.Instance.Get("traktUserImage");
        TraktConnected = !string.IsNullOrWhiteSpace(TraktUserName);
        _googleService = googleService;
    }
    public ObservableCollection<SettingsItem> Settings { get; set; } = new();
    public ObservableCollection<Country> Countries { get; set; } = new();
    public ObservableCollection<Language> Languages { get; set; } = new();
    public ObservableRangeCollection<ImageQuality> ImageQualities { get; set; } = new();

    [RelayCommand]
    private async Task Back()
    {
        await Shell.Current.GoToAsync("..", true);
    }
    [RelayCommand]
    private async Task Appearing()
    {
        if (_googleService.UserLoggedIn)
        {
            //user = await _googleService.LoginWithGoogleAsync();
            //if (user != null)
            //{
            UserName = _googleService.UserName;
            LoginDescription = "";
            UserImageUrl = _googleService.PhotoUrl;
            LoginText = "View Profile";
            //}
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

        //Settings.Add(new() { Name = "Sign In" });
        Settings.Add(new SettingsItem { Name = "Movie Language Preference", Value = Globals.Language });
        Settings.Add(new SettingsItem { Name = "Region", Value = Globals.Region });
        Settings.Add(new SettingsItem { Name = "Image Quality", Value = Globals.ImageQuality });
        Settings.Add(new SettingsItem { Name = "Rate us on Play Store" });
        Settings.Add(new SettingsItem { Name = "Share the App" });
        Settings.Add(new SettingsItem { Name = "About" });

        foreach (var language in Globals.LanguageMap.Keys.OrderBy(x => x))
            Languages.Add(new Language
            {
                Name = language,
                Selected = Globals.Language == language
            });
        foreach (var region in Globals.CountryMap.Keys.OrderBy(x => x))
            Countries.Add(new Country
            {
                Name = region,
                Selected = Globals.Region == region
            });

        var qualities = new[] { "High", "Medium", "Low" };
        foreach (var q in qualities)
            ImageQualities.Add(new ImageQuality
            {
                Name = q,
                Selected = Globals.ImageQuality == q
            });

        WeakReferenceMessenger.Default.SafeRegister<ChangeLanguageMessage>(this, (_, m) => ChangeLanguage(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ChangeRegionMessage>(this, (_, m) => ChangeRegion(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ImageQualityChangedMessage>(this,
            (_, m) => ChangeImageQuality(m.Value));

        //client = new TraktClient("f454d5cb34222c4e94533b31858d7c4a7a13facb038b3bfce33c96903b12cad8", "9f16fd3d48f3680fa9027e47f5ace48359b72b88cea533a57138de2d0e530d9f");

        //return Task.CompletedTask;
    }

    public void ChangeLanguage(string message)
    {
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Language changed from {Settings[0].Value} to {message}"));
        Settings[0] = new SettingsItem { Name = "Movie Language Preference", Value = message };
    }

    public void ChangeRegion(string message)
    {
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Country changed from {Settings[1].Value} to {message}"));
        Settings[1] = new SettingsItem { Name = "Region", Value = message };
    }

    public void ChangeImageQuality(string message)
    {
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Image quality changed from {Settings[2].Value} to {message}"));
        Settings[2] = new SettingsItem { Name = "Image Quality", Value = message };
    }

    [RelayCommand]
    private async Task OpenTraktProfile()
    {
        //await Shell.Current.GoToAsync(nameof(TraktProfilePage), true);
    }
    IFirebaseUser user;
    [RelayCommand]
    private async Task SignInWithGoogle()
    {
        try
        {
            if (_googleService.UserLoggedIn)
            {
                await Shell.Current.GoToAsync(nameof(ProfilePage), true);
            }
            else
            {
                user = await _googleService.LoginWithGoogleAsync();
                if (user != null)
                {
                    Globals.LastLoginTime = DateTime.Now;
                    UserName = user.DisplayName;
                    LoginDescription = "";
                    UserImageUrl = user.PhotoUrl;
                    LoginText = "View Profile";
                }
            }
        }
        catch (Exception ex)
        {
            await App.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }

    [RelayCommand]
    private async Task OnItemSelected(SettingsItem item)
    {
        switch (item.Name)
        {
            case "Movie Language Preference":
                await MopupService.Instance.PushAsync(new LanguagePopup(this));
                break;
            case "Region":
                await MopupService.Instance.PushAsync(new CountryPopup(this));
                break;
            case "Image Quality":
                await MopupService.Instance.PushAsync(new ImageQualityPopup(this));
                break;
            case "Rate us on Play Store":
                await Launcher.Default.OpenAsync("https://play.google.com/store/apps/details?id=com.dpjha.moviebuddy");
                break;
            case "Share the App":
                await Share.RequestAsync(new ShareTextRequest
                {
                    Uri = "https://play.google.com/store/apps/details?id=com.dpjha.moviebuddy",
                    Title = $"Share {AppInfo.Current.Name}"
                });
                break;
            case "About":
                await MopupService.Instance.PushAsync(new AboutPopup(this));
                break;
        }
    }
}