namespace Movieverse;

public partial class App : Application
{
    // Add this static property
    public static IServiceProvider ServiceProvider { get; private set; }

    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();

        // Store the provider here!
        ServiceProvider = serviceProvider;

        // Set the initial loading page
        MainPage = ServiceProvider.GetRequiredService<Pages.LoadingPage>();
    }

    protected override Window CreateWindow(IActivationState activationState)
    {
        if (Windows.Count > 0)
            return Windows[0];

        return base.CreateWindow(activationState);
    }
}
