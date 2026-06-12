namespace Movieverse.Helpers;

/// <summary>
/// Maps TMDB provider IDs to Android package names and Play Store URLs.
/// On tap: tries to launch the streaming app directly. If not installed,
/// falls back to the Play Store listing.
/// </summary>
public static class WatchProviderLauncher
{
    public static bool IsSupported(int providerId) => ProviderMap.ContainsKey(providerId);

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
        { 237,  ("com.sonyliv",                       "https://play.google.com/store/apps/details?id=com.sonyliv") },
        { 122, ("in.startv.hotstar", "https://play.google.com/store/apps/details?id=in.startv.hotstar") },
        { 110, ("in.startv.hotstar", "https://play.google.com/store/apps/details?id=in.startv.hotstar") },
        { 220,  ("com.zee5.android",                  "https://play.google.com/store/apps/details?id=com.zee5.android") },
        //{ 237, ("in.startv.hotstar", "https://play.google.com/store/apps/details?id=in.startv.hotstar") },
        { 2336, ("in.startv.hotstar", "https://play.google.com/store/apps/details?id=in.startv.hotstar") },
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
        // These reliably handle their web URLs via App Links
        { 8,    "https://www.netflix.com/search?q={0}" },
        { 9,    "https://www.primevideo.com/search/ref=atv_nb_sug?ie=UTF8&phrase={0}" },
        { 10,   "https://www.primevideo.com/search/ref=atv_nb_sug?ie=UTF8&phrase={0}" },
        { 119,  "https://www.primevideo.com/search/ref=atv_nb_sug?ie=UTF8&phrase={0}" },
        { 192,  "https://www.youtube.com/results?search_query={0}" },
        { 337,  "https://www.disneyplus.com/search/{0}" },
        { 1899, "https://www.max.com/search?q={0}" },
        { 384,  "https://www.max.com/search?q={0}" },

        // These are best-effort — may open home screen instead of search
        { 122,  "https://www.hotstar.com/in/search?search_query={0}" },
        { 110,  "https://www.hotstar.com/in/search?search_query={0}" },
        //{ 237,  "https://www.hotstar.com/search/{0}" },
        { 2336, "https://www.hotstar.com/search/{0}" },
        { 237,  "https://www.sonyliv.com/search/{0}" },
        { 220,  "https://www.zee5.com/search?q={0}" },
        { 283,  "https://www.crunchyroll.com/search?q={0}" },
        { 386,  "https://www.peacocktv.com/search?q={0}" },
        { 15,   "https://www.hulu.com/search?q={0}" },
        { 11,   "https://mubi.com/search/{0}" },
        { 350,  "https://tv.apple.com/search?term={0}" },
        { 188,  "https://play.google.com/store/search?q={0}&c=movies" },
    };

    /// <summary>
    /// Launches the streaming app if installed, otherwise opens the Play Store listing.
    /// </summary>
    public static async Task LaunchAsync(TmdbService tmdbService, int providerId, int mediaId, string mediaTitle, Models.MediaType type)
    {
        SentryHelper.Send(() => SentrySdk.CaptureMessage(
            $"Attempting to launch provider {providerId} for '{mediaTitle}'"));

        if (!ProviderMap.TryGetValue(providerId, out var entry))
        {
            SentryHelper.Send(() => SentrySdk.CaptureMessage(
                $"Provider {providerId} not found for '{mediaTitle}'"));
            return;
        }

        var providerDomain = SearchUrlMap.TryGetValue(providerId, out string value) ? new Uri(value.Replace("{0}", "")).Host : null;
        if(string.IsNullOrWhiteSpace(providerDomain))
            return;
        try
        {
            var deepLink = await tmdbService.GetDeepLinkUrl(mediaId, providerDomain, type);
            if (!string.IsNullOrWhiteSpace(deepLink))
            {
                await Launcher.Default.OpenAsync(new Uri(deepLink));
                return;
            }
                    
#if ANDROID
            var context = Android.App.Application.Context;

            // 1. Try search URL inside the app
            if (!string.IsNullOrWhiteSpace(mediaTitle)
                && SearchUrlMap.TryGetValue(providerId, out var searchUrl))
            {
                try
                {
                    var encoded = Uri.EscapeDataString(mediaTitle);
                    var url = string.Format(searchUrl, encoded);
                    var intent = new Android.Content.Intent(
                        Android.Content.Intent.ActionView,
                        Android.Net.Uri.Parse(url));
                    intent.SetPackage(entry.Package);
                    intent.AddFlags(Android.Content.ActivityFlags.NewTask);
                    context.StartActivity(intent);
                    return;
                }
                catch (Android.Content.ActivityNotFoundException)
                {
                    // App installed but doesn't handle this URL — fall through to home screen
                }
                catch
                {
                    // Any other error — fall through
                }
            }

            // 2. Open app home screen
            try
            {
                var launchIntent = context.PackageManager?.GetLaunchIntentForPackage(entry.Package);
                if (launchIntent != null)
                {
                    launchIntent.AddFlags(Android.Content.ActivityFlags.NewTask);
                    context.StartActivity(launchIntent);
                    SentryHelper.Send(() => SentrySdk.CaptureMessage(
                        $"Launched provider home {providerId} for '{mediaTitle}'"));
                    return;
                }
            }
            catch { }
#endif
            // 3. App not installed — open Play Store
            SentryHelper.Send(() => SentrySdk.CaptureMessage(
                $"Falling back to store for provider {providerId} for '{mediaTitle}'"));
            await Browser.Default.OpenAsync(entry.StoreUrl, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            SentryHelper.Send(() => SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync("Error", "Could not open the streaming app", "OK");
        }
    }
}