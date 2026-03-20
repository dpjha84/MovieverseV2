using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Platform;
using Mopups.Hosting;
using Mopups.Services;
using Movieverse.Handlers;
using PanCardView;
using Syncfusion.Maui.Toolkit.Hosting;
using TMDbLib.Client;
using Microsoft.Maui.LifecycleEvents;
using Movieverse.Caching;
using Microsoft.Maui.Handlers;

#if ANDROID
using Movieverse.Platforms.Android;
using AWebView = Android.Webkit.WebView;
#endif


//using Plugin.Firebase.Bundled.Shared;

#if ANDROID
using Plugin.AdMob;
using Android.Views;
using Plugin.Firebase.Auth.Google;
using Plugin.Firebase.Bundled.Shared; // Crucial for CrossFirebaseSettings
using Plugin.Firebase.Bundled.Platforms.Android; // Crucial for Android Initialization
using Microsoft.Maui.Controls.Compatibility.Platform.Android;
#endif

namespace Movieverse
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
#if ANDROID
        .ConfigureLifecycleEvents(events =>
        {
            events.AddAndroid(android => android.OnCreate((activity, _) =>
            {
                var googleId = "282538555491-r85bhmod6aeprd6ksr3jsa7q6i6ic8mf.apps.googleusercontent.com";

                // 1. Create the settings object
                var settings = new CrossFirebaseSettings(
                    isAuthEnabled: true,
                    isFirestoreEnabled: true,
                    isAnalyticsEnabled: false,
                    isCrashlyticsEnabled: false,
                    googleRequestIdToken: googleId);

                // 2. Fix the 5-parameter signature by providing nulls for the optional ones
                // Params: activity, activityDelegate, settings, firebaseOptions, name
                CrossFirebase.Initialize(activity, () => activity, settings, null, null);

                // 3. Initialize Google Auth provider
                FirebaseAuthGoogleImplementation.Initialize(googleId);
            }));
        })
        .UseAdMob()
#endif
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionToolkit()
                .UseCardsView()

                .ConfigureMopups()
                .UseSentry(options =>
                {
                    options.Dsn =
                         "https://40a8d8b804934ad18423f1115600179d@o4505365364998144.ingest.sentry.io/4505443665969152";
#if DEBUG
                    options.Debug = true;
                    options.TracesSampleRate = 1.0;
#else
                    // Reduce Sentry debugging and sampling in release to reduce overhead
                    options.Debug = false;
                    options.TracesSampleRate = 0.1;
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    //fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    //fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    //fonts.AddFont("SegoeUI-Semibold.ttf", "SegoeSemibold");
                    fonts.AddFont("FluentSystemIcons-Regular.ttf", FluentUI.FontFamily);
                    fonts.AddFont("ProductSans-Regular.ttf", "ProductSans");
                });
                //.ConfigureMauiHandlers(handlers =>
                //{
                //    handlers.AddHandler(typeof(Entry), typeof(EntryViewHandler));
                //});
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("Placeholder", static (h, v) =>
            {
#if ANDROID
                h.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf((Android.Graphics.Color)ToAndroid(Colors.Transparent));
#endif
#if ANDROID29_0_OR_GREATER
                try
                {
                    // Only access TextCursorDrawable on Android 29+
                    h.PlatformView.TextCursorDrawable?.SetTint(Colors.White.ToPlatform());
                }
                catch (Exception e)
                {
                    //SentryHelper.SendException(e);
                }
#endif
            });
            builder.Services.AddSingleton(Connectivity.Current);
            builder.Services.AddSingleton(MopupService.Instance);
            builder.Services.AddSingleton<OClient>();
            builder.Services.AddSingleton<StorageService>();
            builder.Services.AddSingleton<ILocalCache, MauiLocalCache>();
            // Register an IHttpClientFactory named client for TMDb API to configure timeouts, headers and handlers
            builder.Services.AddHttpClient("tmdb", client =>
            {
                client.BaseAddress = new Uri("https://api.themoviedb.org");
                client.Timeout = TimeSpan.FromSeconds(30);
                try
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("Movieverse/1.0 (+https://example.com)");
                    client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
                }
                catch { }
            })
            // Attach retry handler implemented with Polly
            .AddHttpMessageHandler<TmdbRetryHandler>();
            builder.Services.AddSingleton(new TMDbClient(TmdbService.ApiKey));
            builder.Services.AddSingleton<TmdbService>();
            builder.Services.AddTransient<TmdbRetryHandler>();
            builder.Services.AddSingletonWithShellRoute<MainPage, MoviesViewModel>(nameof(MainPage));
            builder.Services.AddTransientWithShellRoute<SearchPage, SearchViewModel>(nameof(SearchPage));
            builder.Services.AddTransientWithShellRoute<DetailsPage, MonkeyDetailsViewModel>(nameof(DetailsPage));
            builder.Services.AddTransientWithShellRoute<SeriesDetailsPage, SeriesDetailsViewModel>(nameof(SeriesDetailsPage));
            builder.Services.AddTransientWithShellRoute<ItemsPage, ItemsPageModel>(nameof(ItemsPage));
            builder.Services.AddTransientWithShellRoute<CastDetailsPage, CastDetailsViewModel>(nameof(CastDetailsPage));
            builder.Services.AddTransientWithShellRoute<FullScreenImagesPage, FullScreenImagesPageModel>(nameof(FullScreenImagesPage));
            builder.Services.AddTransientWithShellRoute<SeasonDetailsPage, SeasonDetailsPageModel>(nameof(SeasonDetailsPage));
            builder.Services.AddTransientWithShellRoute<EpisodeDetailsPage, EpisodeDetailsPageModel>(nameof(EpisodeDetailsPage));
            builder.Services.AddTransientWithShellRoute<VideoPage, FullScreenImagePageModel>(nameof(VideoPage));
            builder.Services.AddTransientWithShellRoute<SettingsPage, SettingsPageModel>(nameof(SettingsPage));
            builder.Services.AddTransientWithShellRoute<ProfilePage, ProfilePageModel>(nameof(ProfilePage));
            builder.Services.AddTransientWithShellRoute<TrailersPage, TrailersPageModel>(nameof(TrailersPage));
            builder.Services.AddTransientWithShellRoute<WatchlistPage, WatchlistPageModel>(nameof(WatchlistPage));
            builder.Services.AddTransientWithShellRoute<HistoryPage, HistoryPageModel>(nameof(HistoryPage));
            builder.Services.AddTransientWithShellRoute<FavoritePeoplePage, FavoritePeoplePageModel>(nameof(FavoritePeoplePage));
            builder.Services.AddTransientWithShellRoute<LoadingPage, LoadingPageModel>(nameof(LoadingPage));
            builder.Services.AddTransientWithShellRoute<LoginPage, LoginPageModel>(nameof(LoginPage));
            builder.Services.AddSingletonWithShellRoute<WelcomePage, IntroScreenViewModel>(nameof(WelcomePage));
            builder.Services.AddTransientWithShellRoute<DisclaimerPage, MoviesViewModel>(nameof(DisclaimerPage));
            builder.Services.AddTransientWithShellRoute<CustomizePreferencesPage, PreferencesViewModel>(nameof(CustomizePreferencesPage));
            builder.Services.AddSingleton<INavigationService, MauiNavigationService>();
            builder.Services.AddSingleton<IAuthService, FirebaseAuthService>();
#if ANDROID
            builder.Services.AddSingleton<IGoogleAuthService, Movieverse.Platforms.Android.GoogleAuthService>();
#endif
            //ConfigureWebView();
            var app = builder.Build();
            return app;
        }

        private static void ConfigureWebView()
        {
#if ANDROID
        // Step 1 — Inject WebView settings
        WebViewHandler.Mapper.AppendToMapping("YouTubeSettings", (handler, view) =>
        {
            var settings = handler.PlatformView.Settings;

            settings.JavaScriptEnabled = true;
            settings.DomStorageEnabled = true;
            settings.MediaPlaybackRequiresUserGesture = false;
            settings.AllowFileAccess = true;
            settings.MixedContentMode =
                global::Android.Webkit.MixedContentHandling.AlwaysAllow;

            settings.UserAgentString =
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
                "AppleWebKit/537.36 (KHTML, like Gecko) " +
                "Chrome/124.0.0.0 Safari/537.36";

            handler.PlatformView.SetLayerType(
                global::Android.Views.LayerType.Hardware, null);
        });

        // Step 2 — Override WebViewClient using the exact mapper key from MAUI source
        // Key is nameof(WebViewClient) as defined in WebViewHandler.cs
        WebViewHandler.Mapper.ModifyMapping(
            nameof(AWebView.WebViewClient),
            (handler, view, action) =>
            {
                handler.PlatformView.SetWebViewClient(
                    new YouTubeWebViewClient(handler));
            });

        // Step 3 — Override WebChromeClient using exact mapper key from MAUI source
        // Key is nameof(WebChromeClient) as defined in WebViewHandler.cs
        WebViewHandler.Mapper.ModifyMapping(
            nameof(AWebView.WebChromeClient),
            (handler, view, action) =>
            {
                handler.PlatformView.SetWebChromeClient(
                    new YouTubeWebChromeClient(handler));
            });
#endif
        }

        public static object ToAndroid(Microsoft.Maui.Graphics.Color self)
        {
#if ANDROID
            return new Android.Graphics.Color((byte)(255f * self.Red), (byte)(255f * self.Green), (byte)(255f * self.Blue), (byte)(255f * self.Alpha));
#else
            return null;
#endif
        }
    }
}
