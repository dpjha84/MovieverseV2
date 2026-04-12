using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Plugin.Firebase.Auth.Google;

namespace Movieverse
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                               ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            SetStatusBarColor();
        }

        private void SetStatusBarColor()
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(23)) return;

            Window.SetStatusBarColor(Android.Graphics.Color.ParseColor("#17171a"));

            if (OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                // Android 11+ — use InsetsController
                Window.InsetsController?.SetSystemBarsAppearance(
                    0,                                          // 0 = light icons (white) for dark background
                    (int)WindowInsetsControllerAppearance.LightStatusBars);
            }
            else
            {
                // Android 6-10 — use legacy SystemUiVisibility
#pragma warning disable CA1422
                Window.DecorView.SystemUiVisibility = 0;        // 0 = light icons
#pragma warning restore CA1422
            }
        }

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            FirebaseAuthGoogleImplementation.HandleActivityResultAsync(requestCode, resultCode, data);
        }
    }
}