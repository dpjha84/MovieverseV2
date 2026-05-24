using CommunityToolkit.Maui.Alerts;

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
