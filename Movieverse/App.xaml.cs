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
            ServiceProvider = serviceProvider;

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
        if (Windows.Count > 0)
            return Windows[0];

        return base.CreateWindow(activationState);
    }
}
