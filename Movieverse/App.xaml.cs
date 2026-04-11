using System.Diagnostics;
#if ANDROID
using Plugin.AdMob.Services;
#endif

namespace Movieverse;

public partial class App : Application
{
    // Add this static property
    public static IServiceProvider ServiceProvider { get; private set; }

    public App(IServiceProvider serviceProvider)
    {
        try
        {
            InitializeComponent();
            ServiceProvider = serviceProvider;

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

    protected override Window CreateWindow(IActivationState activationState)
    {
        // Check if there's already a window
        if (Windows.Count > 0)
            return Windows[0];

        // Create a new window with your main page
        var mainPage = ServiceProvider?.GetService<LoadingPage>();
        return new Window(mainPage);
    }
}
