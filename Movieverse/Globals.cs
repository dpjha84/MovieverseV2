using CommunityToolkit.Maui.Alerts;
using System.Globalization;

namespace Movieverse;

public enum PageType
{
    NowPlayingMoviesPage,
    TopRatedMoviesPage,
    PopularMoviesPage,
    UpcomingMoviesPage,
    SearchPage,
    WatchlistPage,
    SettingsPage,
    NetflixOriginalsPage,
    AmazonPrimeOriginalsPage,
    TrendingMoviesPage,
    PopularPersonsPage,
    FavoritePeoplePage,
    DetailsPage,
    SeriesDetailsPage,
    SeasonDetailsPage,
    CastDetailsPage,
    TestPage,
    FullScreenImagesPage,
    VideoPage,
    TraktProfilePage,
    ItemsPage,
    HomePage,
    SeriesPage,
    IntroScreenView,
    OnTheAir,
    Trending,
    AiringToday,
    Popular,
    TopRated
}

public class ToastHelper
{
    public static void Show(string message)
    {
#if DEBUG
        MainThread.BeginInvokeOnMainThread(async () =>
            await Toast.Make(message).Show());
#endif
    }
}

public class SentryHelper
{
    public static void Send(Action action)
    {
#if DEBUG
        return;
#endif
        Task.Run(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        });
    }

    public static void SendException(Exception exception)
    {
#if DEBUG
        return;
#endif
        Task.Run(() =>
        {
            try
            {
                SentrySdk.CaptureException(exception);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        });
    }
}

public enum ImageType
{
    Poster,
    Backdrop,
    Profile
}

public static class AppConstants
{
    // TMDB Image Prefixes
    public static string TmdbImageBackdropPrefix = "https://image.tmdb.org/t/p/w780/";
    public static string TmdbImagePosterPrefix = "https://image.tmdb.org/t/p/w342/";
    public static string TmdbImageProfilePrefix = "https://image.tmdb.org/t/p/h632/";

    public static string TmdbImageBackdropPrefixHigh = "https://image.tmdb.org/t/p/original/";
    public static string TmdbImagePosterPrefixHigh = "https://image.tmdb.org/t/p/original/";
    public static string TmdbImageProfilePrefixHigh = "https://image.tmdb.org/t/p/original/";

    public static string TmdbImageBackdropPrefixLow = "https://image.tmdb.org/t/p/w300/";
    public static string TmdbImagePosterPrefixLow = "https://image.tmdb.org/t/p/w154/";
    public static string TmdbImageProfilePrefixLow = "https://image.tmdb.org/t/p/w185/";

    public static readonly Dictionary<string, string> LanguageMap = new()
    {
        { "All", null }, { "Arabic", "ar" }, { "Bengali", "bn" }, { "English", "en" },
        { "French", "fr" }, { "German", "de" }, { "Hindi", "hi" }, { "Italian", "it" },
        { "Japanese", "ja" }, { "Kannada", "kn" }, { "Korean", "ko" }, { "Malayalam", "ml" },
        { "Nepali", "ne" }, { "Portuguese", "pt" }, { "Russian", "ru" }, { "Spanish", "es" },
        { "Tamil", "ta" }, { "Telugu", "te" }, { "Turkish", "tr" }, { "Urdu", "ur" },
        { "Gujarati", "gu" }, { "Polish", "pl" }
    };

    public static Dictionary<string, string> LanguageMap1 = new()
    {
        { "ar", "Arabic" },
        { "bn", "Bengali" },
        { "en", "English" },
        { "fr", "French" },
        { "de", "German" },
        { "hi", "Hindi" },
        { "it", "Italian" },
        { "ja", "Japanese" },
        { "kn", "Kannada" },
        { "ko", "Korean" },
        { "ml", "Malayalam" },
        { "ne", "Nepali" },
        { "pt", "Portuguese" },
        { "ru", "Russian" },
        { "es", "Spanish" },
        { "ta", "Tamil" },
        { "te", "Telugu" },
        { "tr", "Turkish" },
        { "ur", "Urdu" },
        { "gu", "Gujarati" },
        { "pl", "Polish" }
    };

    public static readonly Dictionary<string, string> CountryMap = new()
    {
        { "Saudi Arabia", "SB" }, { "United Kingdom", "GB" }, { "United States", "US" },
        { "France", "FR" }, { "Germany", "DE" }, { "India", "IN" }, { "Japan", "JP" },
        { "China", "CN" }, { "Brazil", "BR" }, { "Korea", "KO" }, { "Malaysia", "MY" },
        { "Nepal", "NP" }, { "Pakistan", "PK" }, { "Russia", "RU" }, { "Spain", "ES" },
        { "Turkey", "TR" }, { "Austria", "AT" }, { "Australia", "AU" }
    };

    public static readonly Dictionary<int, string> GenreMap = new()
    {
        { 28, "Action" }, { 12, "Adventure" }, { 16, "Animation" }, { 35, "Comedy" },
        { 80, "Crime" }, { 99, "Documentary" }, { 18, "Drama" }, { 10751, "Family" },
        { 14, "Fantasy" }, { 36, "History" }, { 27, "Horror" }, { 10402, "Music" },
        { 9648, "Mystery" }, { 10749, "Romance" }, { 878, "Science Fiction" },
        { 10770, "TV Movie" }, { 53, "Thriller" }, { 10752, "War" }, { 37, "Western" }
    };

    public static string GetImagePrefix(ImageType quality, string type = "poster")
    {
        return GetImagePrefix(quality.ToString(), type);
    }

    public static string GetImagePrefix(string quality, string type = "poster")
    {
        return quality switch
        {
            "High" => type == "poster" ? TmdbImagePosterPrefixHigh : TmdbImageBackdropPrefixHigh,
            "Low" => type == "poster" ? TmdbImagePosterPrefixLow : TmdbImageBackdropPrefixLow,
            _ => type == "poster" ? TmdbImagePosterPrefix : TmdbImageBackdropPrefix
        };
    }

    public static string GetImageSource(string prefix, string imageId)
    {
        if (string.IsNullOrWhiteSpace(imageId))
        {
            if (prefix == TmdbImageBackdropPrefix || prefix == TmdbImagePosterPrefix)
                return "noposter";
            return "nocast";
        }

        return $"{prefix}{imageId}";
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
                _language = Preferences.Default.Get("MovieLanguage", GetDefaultLanguage());
                _region = Preferences.Default.Get("Region", GetDefaultRegion());
                _imageQuality = Preferences.Default.Get("ImageQuality", "Medium");
            });
            // Mark as finished
            _initSource.TrySetResult();
        }
        catch (Exception ex) { _initSource.TrySetException(ex); }
    }

    //private string GetDefaultLanguage()
    //{
    //    var deviceLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    //    // Your existing logic for India/Hindi default
    //    if (RegionInfo.CurrentRegion.TwoLetterISORegionName == "IN") return "Hindi";
    //    return "English";
    //}
    private string GetDefaultLanguage()
    {
        return "All";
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
