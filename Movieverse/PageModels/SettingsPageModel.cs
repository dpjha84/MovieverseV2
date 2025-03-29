using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mopups.Services;
using Movieverse.Caching;
using Movieverse.Pages;
using System.Collections.ObjectModel;
using TMDbLib.Objects.Countries;
using TMDbLib.Objects.Languages;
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

public partial class PreferencesViewModel : SettingsPageModel
{
	public PreferencesViewModel(StorageService storageService, TmdbService tmdbService) : base(storageService, tmdbService)
	{
		
	}

    [RelayCommand]
    private Task RefreshAsync()
    {
		Settings.Clear();
		Countries.Clear();
		Languages.Clear();
		ImageQualities.Clear();

		Settings.Add(new SettingsItem { Name = "Movie Language Preference", Value = Globals.Language });
		Settings.Add(new SettingsItem { Name = "Region", Value = Globals.Region });
		Settings.Add(new SettingsItem { Name = "Image Quality", Value = Globals.ImageQuality });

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

		return Task.CompletedTask;
	}	
}

public partial class SettingsPageModel : ObservableObject
{
    private readonly StorageService _storageService;
    private readonly TmdbService _tmdbService;

    [ObservableProperty] private string _appName = AppInfo.Current.Name;

    [ObservableProperty] private string _appVersion = AppInfo.Current.VersionString;

    [ObservableProperty] private string authorizationUrl;

    [ObservableProperty] private string authPin;

    //private TraktClient client;

    [ObservableProperty] private bool traktConnected;

    [ObservableProperty] private string traktUserImage;

    [ObservableProperty] private string traktUserName;

    public SettingsPageModel(StorageService storageService, TmdbService tmdbService)
    {
        TraktUserName = LocalCache.Instance.Get("traktUserName");
        TraktUserImage = LocalCache.Instance.Get("traktUserImage");
        TraktConnected = !string.IsNullOrWhiteSpace(TraktUserName);
        _storageService = storageService;
        _tmdbService = tmdbService;
        //if (!string.IsNullOrWhiteSpace(TraktUserName))
        //{
        // traktConnected = true;
        //}
    }

    public bool TraktNotConnected => !traktConnected;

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
    private void Refresh()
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

    //[RelayCommand]
    //private async Task SignOutTrakt()
    //{
    //    client = new TraktClient("f454d5cb34222c4e94533b31858d7c4a7a13facb038b3bfce33c96903b12cad8",
    //        "9f16fd3d48f3680fa9027e47f5ace48359b72b88cea533a57138de2d0e530d9f");

    //    var accessToken = LocalCache.Instance.Get("accessToken");
    //    var refreshToken = LocalCache.Instance.Get("refreshToken");
    //    client.Authentication.Authorization.AccessToken = accessToken;
    //    client.Authentication.Authorization.RefreshToken = refreshToken;
    //    var response = await client.Authentication.RevokeAuthorizationAsync();
    //    if (response.IsSuccess)
    //    {
    //        await Snackbar.Make("Trakt disconnected").Show();
    //        TraktConnected = false;
    //        LocalCache.Instance.Set("traktUserName", null);
    //    }
    //}

    [RelayCommand]
    private async Task AuthorizeTrakt()
    {
        await Launcher.Default.OpenAsync(AuthorizationUrl);

        //var code = "F2CD227A";
        //TraktResponse<ITraktAuthorization> authorizationResponse = await client.Authentication.GetAuthorizationAsync(AuthPin);


        //if (authorizationResponse.IsSuccess)
        // ToastHelper.Show("Trakt connected");

        //var settings = await client.Users.GetSettingsAsync();

        //var movies = await client.Users.GetWatchedMoviesAsync(settings.Value.User.Username);

        //movies.Value.ToList().ForEach(x => Console.WriteLine(x.Movie.Title));
        //ToastHelper.Show("user data retrieved");
    }

    //[RelayCommand]
    //private async Task ConnectToTrakt()
    //{
    //    var traktUserName = LocalCache.Instance.Get("traktUserName");
    //    if (!string.IsNullOrWhiteSpace(traktUserName))
    //    {
    //        traktConnected = true;
    //        return;
    //    }

    //    //LocalCache.Instance.Set("accessToken", "95fc77b80422bf8b9f59a5776091de2e88b075bee09e5759d7152ad7c7ef5376");
    //    //LocalCache.Instance.Set("refreshToken", "bbcb8a2585260a72497f811c129106491eca9db02807b032739728e209f12cd2");
    //    //LocalCache.Instance.Get("cf9e9a9c2a35c65775f4d297717020063db8d468aed88b3bb29f22f79eadd4d2");
    //    //string refreshToken = "68d151ca768e943f365d3be525fb55881dbe235407fbc583900add5c2dfdc11c";
    //    string accessToken = null;
    //    string refreshToken = null;
    //    if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(refreshToken))
    //    {
    //        var device = await client.Authentication.GenerateDeviceAsync();

    //        AuthPin = device.Value.UserCode;
    //        await Shell.Current.DisplayAlert($"{AuthPin}", "Enter this code on next screen to connect to Trakt.", "OK");
    //        var url = device.Value.VerificationUrl;

    //        var req = await Launcher.Default.OpenAsync(url);
    //        while (true)
    //        {
    //            var authorization = await client.Authentication.PollForAuthorizationAsync();
    //            if (authorization.IsSuccess)
    //            {
    //                accessToken = authorization.Value.AccessToken;
    //                refreshToken = authorization.Value.RefreshToken;
    //                LocalCache.Instance.Set("accessToken", accessToken);
    //                LocalCache.Instance.Set("refreshToken", refreshToken);
    //                break;
    //            }

    //            await Task.Delay(500);
    //        }
    //    }

    //    var accessTokenRevoked = await client.Authentication.CheckIfAccessTokenWasRevokedOrIsNotValidAsync(accessToken);
    //    var authRevoked = await client.Authentication.CheckIfAuthorizationIsExpiredOrWasRevokedAsync();


    //    client.Authentication.Authorization.AccessToken = accessToken;
    //    client.Authentication.Authorization.RefreshToken = refreshToken;
    //    var authorization1 = await client.Authentication.RefreshAuthorizationAsync();
    //    if (authorization1.IsSuccess)
    //    {
    //        LocalCache.Instance.Set("accessToken", authorization1.Value.AccessToken);
    //        LocalCache.Instance.Set("refreshToken", authorization1.Value.RefreshToken);
    //    }

    //    var settings = await client.Users.GetSettingsAsync();
    //    LocalCache.Instance.Set("traktUserName", settings.Value.User.Username);
    //    LocalCache.Instance.Set("traktUserImage", settings.Value.User.Images.Avatar.Full);
    //    //LocalCache.Instance.Set("traktUserSettings1", JsonSerializer.Serialize(settings.Value));
    //    TraktConnected = true;
    //    var movies = await client.Users.GetWatchedMoviesAsync(settings.Value.User.Username);

    //    traktUserName = settings.Value.User.Username;
    //    TraktUserImage = settings.Value.User.Images.Avatar.Full;

    //    await Snackbar.Make($"Trakt connected. Hello {settings.Value.User.Username}").Show();

    //    _storageService.ClearWatchHistory();
    //    movies.Value.ToList().ForEach(async x =>
    //    {
    //        var media = await _tmdbService.GetMovieAsync((int)x.Movie.Ids.Tmdb!);

    //        if (!_storageService.IsHistory((int)x.Movie.Ids.Tmdb!))
    //        {
    //            var wvm = new WatchableVisualMedia
    //            {
    //                Id = (int)x.Movie.Ids.Tmdb!,
    //                Name = x.Title,
    //                Image = Globals.GetImageSource(Globals.GetImagePrefix(ImageType.Poster), media.PosterPath)
    //            };
    //            _storageService.AddToHistory(wvm);
    //        }
    //    });
    //    return;
    //    ToastHelper.Show("user data retrieved");


    //    //      await Launcher.Default.OpenAsync(authorizationUrl);

    //    //var code = "F2CD227A";
    //    //TraktResponse<ITraktAuthorization> authorizationResponse = await client.Authentication.GetAuthorizationAsync(AuthPin);


    //    //if (authorizationResponse.IsSuccess)
    //    //	ToastHelper.Show("Trakt connected");

    //    //var settings = await client.Users.GetSettingsAsync();

    //    //var movies = await client.Users.GetWatchedMoviesAsync(settings.Value.User.Username);

    //    //await Snackbar.Make($"Trakt connected. Hello {settings.Value.User.Username}").Show();

    //    //movies.Value.ToList().ForEach(x => Console.WriteLine(x.Movie.Title));
    //    //ToastHelper.Show("user data retrieved");
    //}

    [RelayCommand]
    private async Task OnItemSelected(SettingsItem item)
    {
        switch (item.Name)
        {
            //     case "Sign In":
            //      var response = await ConnectToTrakt();
            //      traktUserName = response?.User?.Username;
            //      traktUserImage = response.User.Images.Avatar.Full;
            ////Settings[0].Image = response.User.Images.Avatar.Full;
            //      break;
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