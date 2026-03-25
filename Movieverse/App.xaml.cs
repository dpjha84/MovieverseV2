using System.Diagnostics;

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

            // Store the provider here!
            ServiceProvider = serviceProvider;
            var settings = ServiceProvider.GetRequiredService<ISettingsService>();
            _ = Task.Run(async () => await settings.InitializeAsync());

            //MainPage = ServiceProvider.GetRequiredService<Pages.LoadingPage>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error initializing App: {ex.Message}");
        }
        
        //var settings = ServiceProvider.GetRequiredService<ISettingsService>();
        //_ = Task.Run(async () => await settings.InitializeAsync());

        // Set the initial loading page
        //MainPage = ServiceProvider.GetRequiredService<Pages.LoadingPage>();
    }

    //public App()
    //{
    //    InitializeComponent();
    //}


    protected override Window CreateWindow(IActivationState? activationState)
    {
        var loadingPage = ServiceProvider.GetRequiredService<Pages.LoadingPage>();

        // Set it as the root of the Window
        return new Window(loadingPage);
    }
}
