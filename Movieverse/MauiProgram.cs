using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Mopups.Hosting;
using Mopups.Services;
using Movieverse.Handlers;
using PanCardView;
//using Plugin.MauiMTAdmob;
using Syncfusion.Maui.Toolkit.Hosting;
using TMDbLib.Client;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.LifecycleEvents;
using Plugin.AdMob;
#if ANDROID
using Android.Views;

#endif


#if ANDROID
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
//#if ANDROID
//   .ConfigureLifecycleEvents(lifecycleBuilder =>
//   {
//       lifecycleBuilder.AddAndroid(a =>
//           a.OnCreate((activity, state) =>
//           {
//               activity.Window?.SetDecorFitsSystemWindows(true);
//           })
//       );
//   })
//#endif
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionToolkit()
                .UseCardsView()
                .UseAdMob()
                .ConfigureMopups()
                .UseMauiCommunityToolkit()
                .UseSentry(options =>
                {
                    options.Dsn =
                         "https://40a8d8b804934ad18423f1115600179d@o4505365364998144.ingest.sentry.io/4505443665969152";

                    options.Debug = true;

                    options.TracesSampleRate = 1.0;
                })
                .ConfigureFonts(fonts =>
                {
                    //fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    //fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    //fonts.AddFont("SegoeUI-Semibold.ttf", "SegoeSemibold");
                    fonts.AddFont("FluentSystemIcons-Regular.ttf", FluentUI.FontFamily);
                    fonts.AddFont("ProductSans-Regular.ttf", "ProductSans");
                })
                .ConfigureMauiHandlers(handlers =>
                {
                    //handlers.AddHandler<SearchBar, SearchBarExHandler>();
                    handlers.AddHandler(typeof(Entry), typeof(EntryViewHandler));
                });
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("Placeholder", (h, v) =>
            {
#if ANDROID
                h.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf((Android.Graphics.Color)ToAndroid(Colors.Transparent));
#if ANDROID29_0_OR_GREATER
                try
                {
                    h.PlatformView.TextCursorDrawable.SetTint(Colors.White.ToPlatform());
                }
                catch (Exception e)
                {
                    //SentryHelper.SendException(e);
                }
#endif
#endif
            });
#if DEBUG
            builder.Logging.AddDebug();
            builder.Services.AddLogging(configure => configure.AddDebug());
#endif
            builder.Services.AddSingleton(Connectivity.Current);
            builder.Services.AddSingleton(MopupService.Instance);
            builder.Services.AddSingleton<OClient>();
            builder.Services.AddSingleton<StorageService>();
            builder.Services.AddSingleton(new TMDbClient(TmdbService.ApiKey));
            builder.Services.AddSingleton<TmdbService>();
            builder.Services.AddSingleton<MediaHandler>();
            //builder.Services.AddSingleton<ProjectRepository>();
            //builder.Services.AddSingleton<TaskRepository>();
            //builder.Services.AddSingleton<CategoryRepository>();
            //builder.Services.AddSingleton<TagRepository>();
            //builder.Services.AddSingleton<SeedDataService>();
            //builder.Services.AddSingleton<ModalErrorHandler>();
            builder.Services.AddSingletonWithShellRoute<MainPage, MoviesViewModel>(nameof(MainPage));
            //builder.Services.AddSingleton<SearchViewModel>();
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
            builder.Services.AddTransientWithShellRoute<TrailersPage, TrailersPageModel>(nameof(TrailersPage));
            builder.Services.AddSingletonWithShellRoute<WatchlistPage, WatchlistPageModel>(nameof(WatchlistPage));
            builder.Services.AddSingletonWithShellRoute<HistoryPage, HistoryPageModel>(nameof(HistoryPage));
            builder.Services.AddSingletonWithShellRoute<FavoritePeoplePage, FavoritePeoplePageModel>(nameof(FavoritePeoplePage));
            builder.Services.AddSingletonWithShellRoute<WelcomePage, IntroScreenViewModel>(nameof(WelcomePage));
            builder.Services.AddTransientWithShellRoute<DisclaimerPage, MoviesViewModel>(nameof(DisclaimerPage));
            builder.Services.AddTransientWithShellRoute<CustomizePreferencesPage, PreferencesViewModel>(nameof(CustomizePreferencesPage));
            //builder.Services.AddSingleton<ProjectListPageModel>();
            //builder.Services.AddSingleton<ManageMetaPageModel>();

            //builder.Services.AddTransientWithShellRoute<ProjectDetailPage, ProjectDetailPageModel>("project");
            //builder.Services.AddTransientWithShellRoute<TaskDetailPage, TaskDetailPageModel>("task");

            return builder.Build();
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
