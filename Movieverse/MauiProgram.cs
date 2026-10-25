using CommunityToolkit.Maui;
using Microsoft.Maui.Platform;
//using Mopups.Hosting;
//using Mopups.Services;
using PanCardView;
using TMDbLib.Client;
using Microsoft.Maui.LifecycleEvents;
using Movieverse.Caching;
using Microsoft.Maui.Handlers;
using DevExpress.Maui;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models.AndroidOption;


#if ANDROID
using Movieverse.Platforms.Android;
using AWebView = Android.Webkit.WebView;
using Plugin.AdMob;
using Android.Views;
using Plugin.Firebase.Auth.Google;
using Plugin.Firebase.Bundled.Shared;
using Plugin.Firebase.Bundled.Platforms.Android;
using Microsoft.Maui.Controls.Compatibility.Platform.Android;
using Movieverse.Services;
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
                .UseDevExpress()               // 1. Registers core DevExpress services and themes
                .UseDevExpressCollectionView()
#if ANDROID
                .ConfigureLifecycleEvents(events =>
                {
                    events.AddAndroid(android => android.OnCreate((activity, _) =>
                    {
                        var googleId = "282538555491-r85bhmod6aeprd6ksr3jsa7q6i6ic8mf.apps.googleusercontent.com";

                        var settings = new CrossFirebaseSettings(
                            isAuthEnabled: true,
                            isFirestoreEnabled: true,
                            isAnalyticsEnabled: true,
                            isCrashlyticsEnabled: false,
                            googleRequestIdToken: googleId);

                        // Use WeakReference to avoid Activity memory leak
                        var weakActivity = new WeakReference<global::Android.App.Activity>(activity);
                        CrossFirebase.Initialize(activity, () =>
                        {
                            weakActivity.TryGetTarget(out var a);
                            return a;
                        }, settings, null, null);

                        FirebaseAuthGoogleImplementation.Initialize(googleId);
                    }));
                })
                .UseAdMob(
                androidDefaultBannerAdUnitId : "ca-app-pub-9351754143985661/7910003742",
                androidDefaultInterstitialAdUnitId : "ca-app-pub-9351754143985661/8006168632"
                )
                    // Test ID: "ca-app-pub-3940256099942544/1033173712"
#endif
                .UseMauiCommunityToolkit()
                .UseLocalNotification(config =>
                {
                    config.AddAndroid(android => android.AddChannel(new AndroidNotificationChannelRequest
                    {
                        Id = "release-reminders",
                        Name = "Release reminders",
                        Description = "Alerts for upcoming movie and TV releases"
                    }));
                })
                .UseCardsView()
                //.ConfigureMopups()
                .UseSentry(options =>
                {
                    options.Dsn =
                        "https://40a8d8b804934ad18423f1115600179d@o4505365364998144.ingest.sentry.io/4505443665969152";
                    options.MaxBreadcrumbs = 25;

                    // 2. Disable heavy automatic tracking that might cause jank
                    // These options are often culprits for large breadcrumb objects
                    // options.IncludeTextInBreadcrumbs = false; // Default is false, keep it that way

                    // 3. (Optional) Filter breadcrumbs before they are saved
                    options.SetBeforeBreadcrumb(breadcrumb =>
                    {
                        // Drop noisy or large breadcrumbs if needed
                        if (breadcrumb.Category == "ui.lifecycle") return null;
                        return breadcrumb;
                    });
                    options.SetBeforeSend(sentryEvent =>
                    {
                        var ex = sentryEvent.Exception;
                        // Silence network timeouts and cancellations — these are connectivity issues, not bugs
                        if (ex is OperationCanceledException) return null;
                        if (ex is TaskCanceledException) return null;
                        if (ex?.Message?.Contains("net_http_request_timedout") == true) return null;
                        // Silence user-cancelled Google sign-in
                        if (ex?.Message?.Contains("12501") == true) return null;
                        return sentryEvent;
                    });
#if DEBUG
                    options.Debug = true;
                    options.TracesSampleRate = 1.0;
#else
                    options.Debug = false;
                    options.TracesSampleRate = 0.1;
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("fluentsystemicons.ttf", "FluentUI");
                    fonts.AddFont("productsans.ttf", "ProductSans");
                });

            // Remove MAUI's default Entry underline and set cursor color on Android
            Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("CustomCursorColor", (handler, view) =>
            {
#if ANDROID
                // Access the internal EditText of the SearchBar
                int searchEditTextId = handler.PlatformView.Resources.GetIdentifier("search_src_text", "id", handler.PlatformView.Context.PackageName);
                if (searchEditTextId > 0)
                {
                    var editText = handler.PlatformView.FindViewById<Android.Widget.EditText>(searchEditTextId);
                    if (editText != null)
                    {
                        // Set the cursor color dynamically (e.g., Purple)
                        var purpleColor = Android.Graphics.Color.White;

                        if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Q)
                        {
                            // Modern Android (API 29+) approach
                            editText.TextCursorDrawable?.SetColorFilter(new Android.Graphics.BlendModeColorFilter(purpleColor, Android.Graphics.BlendMode.SrcAtop));
                        }
                        else
                        {
                            // Older Android approach
                            editText.TextCursorDrawable?.SetColorFilter(purpleColor, Android.Graphics.PorterDuff.Mode.SrcAtop);
                        }
                    }
                }
#endif
            });

                // Core services
                builder.Services.AddSingleton(Connectivity.Current);
            //builder.Services.AddSingleton(MopupService.Instance);
            builder.Services.AddSingleton<OClient>();
            builder.Services.AddSingleton<StorageService>();
            builder.Services.AddSingleton<IReleaseReminderService, ReleaseReminderService>();
            builder.Services.AddSingleton<ReleaseReminderAnalytics>();
            builder.Services.AddSingleton<IWeeklyRecapService, WeeklyRecapService>();
            builder.Services.AddSingleton<ILocalCache, MauiLocalCache>();
            builder.Services.AddSingleton<ISettingsService, SettingsService>();
            builder.Services.AddSingleton<CacheRepo>();
#if ANDROID
            builder.Services.AddSingleton<TrailerAdService>();
#endif

            // Named HttpClient for TMDB with timeout, headers and Polly retry
            builder.Services.AddHttpClient("tmdb", client =>
            {
                client.BaseAddress = new Uri("https://api.themoviedb.org");
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Movieverse/1.0 (+https://example.com)");
                client.DefaultRequestHeaders.Accept.Add(
                    new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            })
            .AddHttpMessageHandler<TmdbRetryHandler>();
            //.AddHttpMessageHandler<TmdbDateFixHandler>();

            // TMDb — lazy singleton to avoid eager construction at startup
            builder.Services.AddSingleton<TMDbClient>(_ =>
            {
                var client = new TMDbClient(TmdbService.ApiKey);
                client.Timeout = TimeSpan.FromSeconds(10);
                return client;
            });
            //builder.Services.AddTransient<TmdbDateFixHandler>();
            builder.Services.AddSingleton<TmdbService>();
            builder.Services.AddSingleton<EnrichmentService>();            
            builder.Services.AddSingleton<PersonalizedPicksService>();
            builder.Services.AddSingleton<PersonalizedPicksAnalytics>();
            builder.Services.AddTransient<TmdbRetryHandler>();

            // Pages + ViewModels
            builder.Services.AddSingletonWithShellRoute<MainPage, MoviesViewModel>(nameof(MainPage));
            builder.Services.AddTransientWithShellRoute<SearchPage, SearchViewModel>(nameof(SearchPage));
            //builder.Services.AddTransientWithShellRoute<DiscoverSearchPage, DiscoverSearchViewModel>(nameof(DiscoverSearchPage));
            builder.Services.AddTransientWithShellRoute<DetailsPage, MonkeyDetailsViewModel>("movie-details");
            builder.Services.AddTransientWithShellRoute<SeriesDetailsPage, SeriesDetailsViewModel>("series-details");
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
            builder.Services.AddTransientWithShellRoute<MyListsPage, MyListsPageModel>(nameof(MyListsPage));
            builder.Services.AddTransientWithShellRoute<FavoritePeoplePage, FavoritePeoplePageModel>(nameof(FavoritePeoplePage));
            builder.Services.AddTransientWithShellRoute<LoadingPage, LoadingPageModel>(nameof(LoadingPage));
            builder.Services.AddTransientWithShellRoute<LoginPage, LoginPageModel>(nameof(LoginPage));
            builder.Services.AddSingletonWithShellRoute<WelcomePage, IntroScreenViewModel>(nameof(WelcomePage));
            builder.Services.AddTransientWithShellRoute<DisclaimerPage, MoviesViewModel>(nameof(DisclaimerPage));
            builder.Services.AddTransientWithShellRoute<CustomizePreferencesPage, PreferencesViewModel>(nameof(CustomizePreferencesPage));
            builder.Services.AddTransientWithShellRoute<FavoritesPage, FavoritesPageModel>(nameof(FavoritesPage));

            // App services
            builder.Services.AddSingleton<INavigationService, MauiNavigationService>();
            builder.Services.AddSingletonWithShellRoute<AboutPage, SettingsPageModel>(nameof(AboutPage));
            //builder.Services.AddSingleton<IAuthService, FirebaseAuthService>();
#if ANDROID
            builder.Services.AddSingleton<IAuthService, Movieverse.Platforms.Android.GoogleAuthService>();
            builder.Services.AddSingleton<IInAppReviewService, Movieverse.Platforms.Android.InAppReviewService>();
#else
            builder.Services.AddSingleton<IInAppReviewService, InAppReviewService>();
#endif

            ConfigureWebView();

            //            Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("NoPadding", (handler, view) =>
            //            {
            //#if ANDROID
            //                handler.PlatformView.InsetTop = 0;
            //                handler.PlatformView.InsetBottom = 0;
            //#endif
            //            });
    //        Newtonsoft.Json.JsonConvert.DefaultSettings = () => new Newtonsoft.Json.JsonSerializerSettings
    //        {
    //            Converters = new List<Newtonsoft.Json.JsonConverter>
    //{
    //    new Newtonsoft.Json.Converters.IsoDateTimeConverter { DateTimeFormat = "yyyy-MM-dd HH:mm:ss 'UTC'" }
    //}
    //        };
            return builder.Build();
        }

        private static void ConfigureWebView()
        {
#if ANDROID
            WebViewHandler.Mapper.AppendToMapping("YouTubeSettings", (handler, view) =>
            {
                var settings = handler.PlatformView.Settings;
                settings.JavaScriptEnabled = true;
                settings.DomStorageEnabled = true;
                settings.MediaPlaybackRequiresUserGesture = false;
                settings.AllowFileAccess = false; // Restricted — not needed for YouTube embeds
                settings.MixedContentMode =
                    global::Android.Webkit.MixedContentHandling.CompatibilityMode; // Safer than AlwaysAllow
                settings.UserAgentString =
                    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
                    "AppleWebKit/537.36 (KHTML, like Gecko) " +
                    "Chrome/124.0.0.0 Safari/537.36";

                // Hardware layer only on the video page — set/clear around animations elsewhere
                handler.PlatformView.SetLayerType(global::Android.Views.LayerType.Hardware, null);
            });

            WebViewHandler.Mapper.ModifyMapping(
                nameof(AWebView.WebViewClient),
                (handler, view, action) =>
                {
                    handler.PlatformView.SetWebViewClient(new YouTubeWebViewClient(handler));
                });

            WebViewHandler.Mapper.ModifyMapping(
                nameof(AWebView.WebChromeClient),
                (handler, view, action) =>
                {
                    handler.PlatformView.SetWebChromeClient(new YouTubeWebChromeClient(handler));
                });
#endif
        }

#if ANDROID
        public static Android.Graphics.Color ToAndroid(Microsoft.Maui.Graphics.Color self)
        {
            return new Android.Graphics.Color(
                (byte)(255f * self.Red),
                (byte)(255f * self.Green),
                (byte)(255f * self.Blue),
                (byte)(255f * self.Alpha));
        }
#else
        public static object ToAndroid(Microsoft.Maui.Graphics.Color self) => null;
#endif
    }
}