using System.Diagnostics;
using Movieverse.Models;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.EventArgs;
#if ANDROID
using Plugin.AdMob.Services;
#endif

namespace Movieverse;

public partial class App : Application
{
    // Add this static property
    public static IServiceProvider ServiceProvider { get; private set; }
    private readonly HashSet<int> _trackedReminderNotifications = new();

    public App(IServiceProvider serviceProvider)
    {
        try
        {
            InitializeComponent();
            ServiceProvider = serviceProvider;
            LocalNotificationCenter.Current.NotificationActionTapped += OnNotificationActionTapped;

#if ANDROID
            // Resolve the service only when on Android
            //var adService = ServiceProvider.GetService<IInterstitialAdService>();
            //adService.PrepareAd(); // Prepare the ad for later use
#endif

            var settings = ServiceProvider.GetRequiredService<ISettingsService>();
            _ = Task.Run(async () => await settings.InitializeAsync());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error initializing App: {ex.Message}");
        }
    }

    private void OnNotificationActionTapped(NotificationActionEventArgs args)
    {
        if (args.IsTapped)
            TrackNotificationReturn(args.Request);
    }

    private void TrackNotificationReturn(NotificationRequest request)
    {
        if (request == null ||
            !_trackedReminderNotifications.Add(request.NotificationId) ||
            !ReleaseReminder.TryGetMediaType(request.ReturningData, out var mediaType))
            return;

        ServiceProvider
            .GetRequiredService<ReleaseReminderAnalytics>()
            .TrackReturnVisit(mediaType);
    }

    protected override Window CreateWindow(IActivationState activationState)
    {
        var launchDetails = LocalNotificationCenter.LaunchNotificationDetails;
        if (launchDetails?.DidNotificationLaunchApp == true)
            TrackNotificationReturn(launchDetails.Request);

        // Check if there's already a window
        if (Windows.Count > 0)
            return Windows[0];

        // Create a new window with your main page
        var mainPage = ServiceProvider?.GetService<LoadingPage>();
        return new Window(mainPage);
    }
}
