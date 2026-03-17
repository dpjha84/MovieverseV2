using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Caching;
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
        try
        {
            Task.Run(() =>
            {
                var deviceName = DeviceInfo.Current.Name;
                if (deviceName is
                    "sdk_gphone64_x86_64"
                    or "EB2103"
                    or "AC2001"
                    or "CPH2613"
                    )
                    return;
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
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    public static void SendException(Exception exception)
    {
        try
        {
            Task.Run(() =>
            {
                try
                {
                    SentrySdk.CaptureException(exception);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }
            });
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
}

public enum ImageType
{
    Poster,
    Backdrop,
    Profile
}

public class Globals
{
    public static string TmdbImageBackdropPrefix = "https://image.tmdb.org/t/p/w780/";
    public static string TmdbImagePosterPrefix = "https://image.tmdb.org/t/p/w342/";
    public static string TmdbImageProfilePrefix = "https://image.tmdb.org/t/p/h632/";

    public static string TmdbImageBackdropPrefixHigh = "https://image.tmdb.org/t/p/original/";
    public static string TmdbImagePosterPrefixHigh = "https://image.tmdb.org/t/p/original/";
    public static string TmdbImageProfilePrefixHigh = "https://image.tmdb.org/t/p/original/";

    public static string TmdbImageBackdropPrefixLow = "https://image.tmdb.org/t/p/w300/";
    public static string TmdbImagePosterPrefixLow = "https://image.tmdb.org/t/p/w154/";
    public static string TmdbImageProfilePrefixLow = "https://image.tmdb.org/t/p/w185/";

    public static Dictionary<string, string> LanguageMap = new()
    {
        { "All", null },
        { "Arabic", "ar" },
        { "Bengali", "bn" },
        { "English", "en" },
        { "French", "fr" },
        { "German", "de" },
        { "Hindi", "hi" },
        { "Italian", "it" },
        { "Japanese", "ja" },
        { "Kannada", "kn" },
        { "Korean", "ko" },
        { "Malayalam", "ml" },
        { "Nepali", "ne" },
        { "Portuguese", "pt" },
        { "Russian", "ru" },
        { "Spanish", "es" },
        { "Tamil", "ta" },
        { "Telugu", "te" },
        { "Turkish", "tr" },
        { "Urdu", "ur" },
        { "Gujarati", "gu" },
        { "Polish", "pl" }
    };

    public static Dictionary<string, string> CountryMap = new()
    {
        { "Saudi Arabia", "SB" },
        { "United Kingdom", "GB" },
        { "United States", "US" },
        { "France", "FR" },
        { "Germany", "DE" },
        { "India", "IN" },
        { "Japan", "JP" },
        { "China", "CN" },
        { "Brazil", "BR" },
        { "Korea", "KO" },
        { "Malaysia", "MY" },
        { "Nepal", "NP" },
        { "Pakistan", "PK" },
        { "Russia", "RU" },
        { "Spain", "ES" },
        { "Turkey", "TR" },
        { "Austria", "AT" },
        { "Australia", "AU" }
    };

    public static Dictionary<string, string> CountryMap1 = new()
    {
        { "SB", "Saudi Arabia" },
        { "GB", "United Kingdom" },
        { "US", "United States" },
        { "FR", "France" },
        { "DE", "Germany" },
        { "IN", "India" },
        { "JP", "Japan" },
        { "CN", "China" },
        { "BR", "Brazil" },
        { "KO", "Korea" },
        { "MY", "Malaysia" },
        { "NP", "Nepal" },
        { "PK", "Pakistan" },
        { "RU", "Russia" },
        { "ES", "Spain" },
        { "TR", "Turkey" },
        { "AT", "Austria" },
        { "AU", "Australia" }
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

    private static string _selectedLanguage;
    private static string _selectedRegion;
    private static string _selectedImageQuality;

    public static Dictionary<int, string> GenreMap = new()
    {
        { 28, "Action" },
        { 12, "Adventure" },
        { 16, "Animation" },
        { 35, "Comedy" },
        { 80, "Crime" },
        { 99, "Documentary" },
        { 18, "Drama" },
        { 10751, "Family" },
        { 14, "Fantasy" },
        { 36, "History" },
        { 27, "Horror" },
        { 10402, "Music" },
        { 9648, "Mystery" },
        { 10749, "Romance" },
        { 878, "Science Fiction" },
        { 10770, "TV Movie" },
        { 53, "Thriller" },
        { 10752, "War" },
        { 37, "Western" },
        { 10759, "Action & Adventure" },
        { 10768, "War & Politics" },
        { 10765, "Sci-Fi & Fantasy" },
        { 10762, "Kids" },
        { 10764, "Reality" },
        { 10763, "News" },
        { 10766, "Soap" },
        { 10767, "Talk" }
    };

    //public static bool DiscoverPageReloadRequired { get; set; }
    public static bool WatchlistReloadRequired { get; set; }
    public static DateTime LastLoginTime { get; set; } = DateTime.MinValue;
    public static DateTime LastDataChangedTime { get; set; } = DateTime.MinValue;

    public static string Lang => LanguageMap[Language];
    public static string Reg => CountryMap[Region];

    public static string Language
    {
        get
        {
            if (_selectedLanguage != null) return _selectedLanguage;
            string languageInDisk;
            try
            {
                languageInDisk = LocalCache.Instance.Get("MovieLanguage");
                if (languageInDisk == null)
                {
                    var deviceLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                    if (LanguageMap1.TryGetValue(deviceLanguage, out var value))
                        languageInDisk = RegionInfo.CurrentRegion.EnglishName == "India" ? "Hindi" : value;
                    else
                        languageInDisk = "All";
                    LocalCache.Instance.Set("MovieLanguage", languageInDisk);
                }
            }
            catch (Exception)
            {
                languageInDisk = "All";
            }

            _selectedLanguage = languageInDisk;
            return _selectedLanguage;
        }
        set
        {
            _selectedLanguage = value;
            LastDataChangedTime = DateTime.Now;
            //WeakReferenceMessenger.Default.Send(new MainPageChangedMessage());
            //DiscoverPageReloadRequired = true;
            LocalCache.Instance.Set("MovieLanguage", _selectedLanguage);
        }
    }

    public static string Region
    {
        get
        {
            if (_selectedRegion != null) return _selectedRegion;
            string regionInDisk;
            try
            {
                regionInDisk = LocalCache.Instance.Get("Region");
                if (regionInDisk == "United States of America")
                    regionInDisk = "United States";

                if (regionInDisk == null)
                {
                    var deviceRegion = RegionInfo.CurrentRegion.TwoLetterISORegionName;
                    regionInDisk = CountryMap1.TryGetValue(deviceRegion, out var value) ? value : "India";
                    LocalCache.Instance.Set("Region", regionInDisk);
                }
            }
            catch (Exception)
            {
                regionInDisk = "India";
            }

            _selectedRegion = regionInDisk;
            return _selectedRegion;
        }
        set
        {
            _selectedRegion = value;
            LastDataChangedTime = DateTime.Now;
            //WeakReferenceMessenger.Default.Send(new MainPageChangedMessage());
            LocalCache.Instance.Set("Region", _selectedRegion);
        }
    }

    public static string ImageQuality
    {
        get
        {
            if (_selectedImageQuality != null) return _selectedImageQuality;
            string qualityInDisk;
            try
            {
                qualityInDisk = LocalCache.Instance.Get("ImageQuality");
                if (qualityInDisk == null)
                {
                    qualityInDisk = "Medium";
                    LocalCache.Instance.Set("ImageQuality", qualityInDisk);
                }
            }
            catch (Exception)
            {
                qualityInDisk = "Medium";
            }

            _selectedImageQuality = qualityInDisk;
            return _selectedImageQuality;
        }
        set
        {
            _selectedImageQuality = value;
            LocalCache.Instance.Set("ImageQuality", _selectedImageQuality);
        }
    }

    public static string GetImagePrefix(ImageType type)
    {
        if (type == ImageType.Poster)
        {
            if (ImageQuality == "High")
                return TmdbImagePosterPrefixHigh;
            if (ImageQuality == "Low")
                return TmdbImagePosterPrefixLow;
            return TmdbImagePosterPrefix;
        }

        if (type == ImageType.Backdrop)
        {
            if (ImageQuality == "High")
                return TmdbImageBackdropPrefixHigh;
            if (ImageQuality == "Low")
                return TmdbImageBackdropPrefixLow;
            return TmdbImageBackdropPrefix;
        }

        if (ImageQuality == "High")
            return TmdbImageProfilePrefixHigh;
        if (ImageQuality == "Low")
            return TmdbImageProfilePrefixLow;
        return TmdbImageProfilePrefix;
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