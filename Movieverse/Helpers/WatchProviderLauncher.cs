namespace Movieverse.Helpers;

/// <summary>
/// Maps TMDB provider IDs to Android package names and Play Store URLs.
/// On tap: tries to launch the streaming app directly. If not installed,
/// falls back to the Play Store listing.
/// </summary>
public static class WatchProviderLauncher
{
    // TMDB provider ID → (Android package name, Play Store URL)
    private static readonly Dictionary<int, (string Package, string StoreUrl)> ProviderMap = new()
    {
        { 8,    ("com.netflix.mediaclient",           "https://play.google.com/store/apps/details?id=com.netflix.mediaclient") },
        { 9,    ("com.amazon.avod.thirdpartyclient",  "https://play.google.com/store/apps/details?id=com.amazon.avod.thirdpartyclient") },
        { 10,   ("com.amazon.avod.thirdpartyclient",  "https://play.google.com/store/apps/details?id=com.amazon.avod.thirdpartyclient") },
        { 119,  ("com.amazon.avod.thirdpartyclient",  "https://play.google.com/store/apps/details?id=com.amazon.avod.thirdpartyclient") },
        { 337,  ("com.disney.disneyplus",             "https://play.google.com/store/apps/details?id=com.disney.disneyplus") },
        { 384,  ("com.hbo.hbonow",                    "https://play.google.com/store/apps/details?id=com.hbo.hbonow") },
        { 1899, ("com.hbo.max",                       "https://play.google.com/store/apps/details?id=com.hbo.max") },
        { 15,   ("com.hulu.plus",                     "https://play.google.com/store/apps/details?id=com.hulu.plus") },
        { 531,  ("com.paramountplus.app",             "https://play.google.com/store/apps/details?id=com.paramountplus.app") },
        { 257,  ("com.fubo.fuboTV",                   "https://play.google.com/store/apps/details?id=com.fubo.fuboTV") },
        { 283,  ("com.crunchyroll.crunchyroid",       "https://play.google.com/store/apps/details?id=com.crunchyroll.crunchyroid") },
        { 190,  ("com.sonyliv",                       "https://play.google.com/store/apps/details?id=com.sonyliv") },
        { 122,  ("com.hotstar.android",               "https://play.google.com/store/apps/details?id=com.hotstar.android") },
        { 110,  ("com.hotstar.android",               "https://play.google.com/store/apps/details?id=com.hotstar.android") },
        { 220,  ("com.zee5.android",                  "https://play.google.com/store/apps/details?id=com.zee5.android") },
        { 237,  ("com.jiocinema",                     "https://play.google.com/store/apps/details?id=com.jiocinema") },
        { 2336,  ("com.jiocinema",                     "https://play.google.com/store/apps/details?id=com.jiocinema") },
        { 11,   ("com.mubi",                          "https://play.google.com/store/apps/details?id=com.mubi") },
        { 350,  ("com.apple.atve.androidtv.appletv",  "https://play.google.com/store/apps/details?id=com.apple.atve.androidtv.appletv") },
        { 386,  ("com.peacocktv.peacockandroid",      "https://play.google.com/store/apps/details?id=com.peacocktv.peacockandroid") },
        { 43,   ("com.starz.starzplay",               "https://play.google.com/store/apps/details?id=com.starz.starzplay") },
        { 37,   ("com.fandangonow",                   "https://play.google.com/store/apps/details?id=com.fandangonow") },
        { 3,    ("com.vudu.android.VideoViewer",      "https://play.google.com/store/apps/details?id=com.vudu.android.VideoViewer") },
        { 192,  ("com.google.android.youtube",        "https://play.google.com/store/apps/details?id=com.google.android.youtube") },
        { 188,  ("com.google.android.videos",         "https://play.google.com/store/apps/details?id=com.google.android.videos") },
        { 2,    ("com.apple.android.music",           "https://play.google.com/store/apps/details?id=com.apple.android.music") },
        { 7,    ("com.itunes.android",                "https://play.google.com/store/apps/details?id=com.apple.android.music") },
    };

    private static readonly Dictionary<int, string> SearchUrlMap = new()
    {
        { 8,    "https://www.netflix.com/search?q={0}" },
        { 9,    "https://www.amazon.com/s?k={0}&i=instant-video" },
        { 10,   "https://www.amazon.com/s?k={0}&i=instant-video" },
        { 337,  "https://www.disneyplus.com/search/{0}" },
        { 122,  "https://www.hotstar.com/in/search?q={0}" },
        { 110,  "https://www.hotstar.com/in/search?q={0}" },
        { 237,  "https://www.jiocinema.com/search/{0}" },
        { 190,  "https://www.sonyliv.com/search/{0}" },
        { 220,  "https://www.zee5.com/search?q={0}" },
        { 192,  "https://www.youtube.com/results?search_query={0}" },
        { 283,  "https://www.crunchyroll.com/search?q={0}" },
        { 11,   "https://mubi.com/search/{0}" },
        { 386,  "https://www.peacocktv.com/search?q={0}" },
        { 15,   "https://www.hulu.com/search?q={0}" },
        { 1899, "https://www.max.com/search?q={0}" },
    };

    /// <summary>
    /// Launches the streaming app if installed, otherwise opens the Play Store listing.
    /// </summary>
    public static async Task LaunchAsync(int providerId, string mediaTitle = null)
    {
        SentryHelper.Send(() => SentrySdk.CaptureMessage($"Attempting to launch provider {providerId} for '{mediaTitle}'"));
        if (!ProviderMap.TryGetValue(providerId, out var entry))
        {
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"provider {providerId} not found for '{mediaTitle}'"));
            return;
        }
        try
        {
#if ANDROID
            var context = Android.App.Application.Context;

            // Try search URL inside the app first
            if (!string.IsNullOrWhiteSpace(mediaTitle) && SearchUrlMap.TryGetValue(providerId, out var searchUrl))
            {
                try
                {
                    var encoded = Uri.EscapeDataString(mediaTitle);
                    var url = string.Format(searchUrl, encoded);
                    var viewIntent = new Android.Content.Intent(Android.Content.Intent.ActionView,
                        Android.Net.Uri.Parse(url));
                    viewIntent.SetPackage(entry.Package);
                    viewIntent.AddFlags(Android.Content.ActivityFlags.NewTask);
                    context.StartActivity(viewIntent);
                    return;
                }
                catch { }
            }

            // Fallback 1: open app home screen
            try
            {
                var launchIntent = context.PackageManager?.GetLaunchIntentForPackage(entry.Package);
                if (launchIntent != null)
                {
                    launchIntent.AddFlags(Android.Content.ActivityFlags.NewTask);
                    context.StartActivity(launchIntent);
                    SentryHelper.Send(() => SentrySdk.CaptureMessage($"Starting provider {providerId} for '{mediaTitle}'"));
                    return;
                }
            }
            catch { }
#endif

            // Fallback 2: app not installed — open Play Store
            SentryHelper.Send(() => SentrySdk.CaptureMessage($"Starting provider from fallback {providerId} for '{mediaTitle}'"));
            await Browser.Default.OpenAsync(entry.StoreUrl, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            // Log and swallow any exceptions to avoid crashing the app
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not open the streaming app", "OK");
        }
    }
}