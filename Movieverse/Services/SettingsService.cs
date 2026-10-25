using Movieverse;
using System.Globalization;

namespace Movieverse.Services;

public class SettingsService : ISettingsService
{
    private string _language;
    private string _region;
    private string _imageQuality;
    private string _streamingProviderIds;
    private string _favoritePicksJson;
    private bool _weeklyRecapNotificationsEnabled;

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

    public string StreamingProviderIds
    {
        get => _streamingProviderIds ?? string.Empty;
        set
        {
            _streamingProviderIds = value ?? string.Empty;
            Preferences.Default.Set("StreamingProviderIds", _streamingProviderIds);
        }
    }

    public string FavoritePicksJson
    {
        get => _favoritePicksJson ?? "[]";
        set
        {
            _favoritePicksJson = value ?? "[]";
            Preferences.Default.Set("FavoritePicks", _favoritePicksJson);
        }
    }

    public bool WeeklyRecapNotificationsEnabled
    {
        get => _weeklyRecapNotificationsEnabled;
        set
        {
            _weeklyRecapNotificationsEnabled = value;
            Preferences.Default.Set("WeeklyRecapNotificationsEnabled", value);
        }
    }

    public IReadOnlySet<int> SelectedStreamingProviderIds =>
        StreamingProviderIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.TryParse(value, out var id) ? id : 0)
            .Where(id => id > 0)
            .ToHashSet();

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
                _streamingProviderIds = Preferences.Default.Get("StreamingProviderIds", string.Empty);
                _favoritePicksJson = Preferences.Default.Get("FavoritePicks", "[]");
                _weeklyRecapNotificationsEnabled = Preferences.Default.Get("WeeklyRecapNotificationsEnabled", false);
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
    string StreamingProviderIds { get; set; }
    string FavoritePicksJson { get; set; }
    bool WeeklyRecapNotificationsEnabled { get; set; }
    IReadOnlySet<int> SelectedStreamingProviderIds { get; }
    string LangCode { get; }
    string RegionCode { get; }
    Task InitializeAsync();
    Task Initialization { get; }

    DateTime LastLoginTime { get; set; }
    DateTime LastDataChangedTime { get; set; }
}
