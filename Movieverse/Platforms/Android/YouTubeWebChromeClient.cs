using Android.Views;
using Android.Webkit;
using Android.Widget;
using Microsoft.Maui.Handlers;

namespace Movieverse.Platforms.Android;

public class YouTubeWebChromeClient : WebChromeClient
{
    private global::Android.Views.View? _customView;
    private ICustomViewCallback? _customViewCallback;
    private readonly IWebViewHandler _handler;

    public YouTubeWebChromeClient(IWebViewHandler handler)
    {
        _handler = handler;
    }

    public override void OnShowCustomView(
        global::Android.Views.View? view,
        ICustomViewCallback? callback)
    {
        if (_customView != null)
        {
            OnHideCustomView();
            return;
        }

        _customView = view;
        _customViewCallback = callback;

        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;

        if (activity?.Window?.DecorView is FrameLayout decorView)
        {
            decorView.AddView(
                _customView,
                new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MatchParent,
                    ViewGroup.LayoutParams.MatchParent));

            // Hide system UI for true fullscreen
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                // API 30+ (Android 11+)
                var windowInsetsController = activity.Window.InsetsController;
                if (windowInsetsController != null)
                {
                    windowInsetsController.Hide(
                        global::Android.Views.WindowInsets.Type.StatusBars() |
                        global::Android.Views.WindowInsets.Type.NavigationBars());

                    windowInsetsController.SystemBarsBehavior =
                        (int)global::Android.Views.WindowInsetsControllerBehavior
                            .ShowTransientBarsBySwipe;
                }
            }
            else
            {
#pragma warning disable CA1422
                activity.Window.DecorView.SystemUiVisibility =
                    (StatusBarVisibility)(
                        SystemUiFlags.Fullscreen |
                        SystemUiFlags.HideNavigation |
                        SystemUiFlags.ImmersiveSticky);
#pragma warning restore CA1422
            }
        }
    }

    public override void OnHideCustomView()
    {
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;

        if (activity?.Window?.DecorView is FrameLayout decorView)
        {
            decorView.RemoveView(_customView);

            // Restore system UI
            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                activity.Window.InsetsController?.Show(
                    global::Android.Views.WindowInsets.Type.StatusBars() |
                    global::Android.Views.WindowInsets.Type.NavigationBars());
            }
            else
            {
#pragma warning disable CA1422
                activity.Window.DecorView.SystemUiVisibility =
                    StatusBarVisibility.Visible;
#pragma warning restore CA1422
            }
        }

        _customView = null;
        _customViewCallback?.OnCustomViewHidden();
    }
}