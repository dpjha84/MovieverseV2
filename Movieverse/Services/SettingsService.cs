using Movieverse;
using System.Globalization;

namespace Movieverse.Services;

public class SettingsService : ISettingsService
{
    private string _language;
    private string _region;
    private string _imageQuality;

    public string Language
    {
        get => _language ?? "All";
        set { _language = value; Preferences.Default.Set("MovieLanguage", value); }
    }

    public string Region
    {
        get => _region ?? "India";
        set { _region = value; Preferences.Default.Set("Region", value); }
    }

    public string ImageQuality
    {
        get => _imageQuality ?? "Medium";
        set { _imageQuality = value; Preferences.Default.Set("ImageQuality", value); }
    }

    // Helper properties for TMDB API calls
    public string LangCode => AppConstants.LanguageMap.TryGetValue(Language, out var code) ? code : null;
    public string RegionCode => AppConstants.CountryMap.TryGetValue(Region, out var code) ? code : "IN";

    public DateTime LastLoginTime { get; set; }
    public DateTime LastDataChangedTime { get; set; }
    private readonly TaskCompletionSource _initSource = new();
    public Task Initialization => _initSource.Task;

    public async Task InitializeAsync()
    {
        try
        {
            // Offload disk reads to a background thread to prevent UI jank
            await Task.Run(() =>
            {
                _region = Preferences.Default.Get("Region", GetDefaultRegion());
                _language = Preferences.Default.Get("MovieLanguage", GetDefaultLanguage());
                _imageQuality = Preferences.Default.Get("ImageQuality", "Medium");
            });
            // Mark as finished
            _initSource.TrySetResult();
        }
        catch (Exception ex) { _initSource.TrySetException(ex); }
    }

    private string GetDefaultLanguage()
    {
        return AppConstants.GetDefaultLanguageForRegion(_region);
    }

    private string GetDefaultRegion()
    {
#if ANDROID
        // SIM country is the most reliable region indicator, independent of language
        var tel = Android.App.Application.Context
            .GetSystemService(Android.Content.Context.TelephonyService)
            as Android.Telephony.TelephonyManager;

        var simCountry = tel?.SimCountryIso?.ToUpper(); // "IN", "GB", "US"
        if (!string.IsNullOrWhiteSpace(simCountry))
        {
            var match = AppConstants.CountryMap
                .FirstOrDefault(x => x.Value.Equals(simCountry, StringComparison.OrdinalIgnoreCase));
            if (match.Key != null) return match.Key;
        }
#endif
        // Fallback for other platforms / no SIM
        var deviceRegion = RegionInfo.CurrentRegion.EnglishName;
        if (deviceRegion == "United States of America") return "United States";
        return deviceRegion;
    }
}

public interface ISettingsService
{
    string Language { get; set; }
    string Region { get; set; }
    string ImageQuality { get; set; }
    string LangCode { get; }
    string RegionCode { get; }
    Task InitializeAsync();
    Task Initialization { get; }

    DateTime LastLoginTime { get; set; }
    DateTime LastDataChangedTime { get; set; }
}
