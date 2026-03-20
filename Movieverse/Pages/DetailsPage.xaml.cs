using Movieverse.PageModels;

namespace Movieverse.Pages;

public partial class DetailsPage : ContentPage
{
    public DetailsPage(MonkeyDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

//    protected override void OnAppearing()
//    {
//        base.OnAppearing();
//#if ANDROID
//        EnableEdgeToEdge();
//#endif
//    }

//    protected override void OnDisappearing()
//    {
//        base.OnDisappearing();
//#if ANDROID
//        DisableEdgeToEdge();
//#endif
//    }

//#if ANDROID
//    private static void EnableEdgeToEdge()
//    {
//        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
//        if (activity?.Window == null) return;

//        AndroidX.Core.View.WindowCompat.SetDecorFitsSystemWindows(activity.Window, false);
//        activity.Window.SetStatusBarColor(Android.Graphics.Color.Transparent);
//        activity.Window.SetNavigationBarColor(Android.Graphics.Color.Transparent);
//    }

//    private static void DisableEdgeToEdge()
//    {
//        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
//        if (activity?.Window == null) return;

//        AndroidX.Core.View.WindowCompat.SetDecorFitsSystemWindows(activity.Window, true);
//        activity.Window.SetStatusBarColor(Android.Graphics.Color.Transparent);
//        activity.Window.SetNavigationBarColor(Android.Graphics.Color.Transparent);
//    }
//#endif
}