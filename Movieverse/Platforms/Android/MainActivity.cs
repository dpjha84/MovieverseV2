using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using AndroidX.Core.View;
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
            AndroidX.Core.SplashScreen.SplashScreen.InstallSplashScreen(this);
            WindowCompat.SetDecorFitsSystemWindows(Window!, false);
            base.OnCreate(savedInstanceState); // ← base first
            
            EnableEdgeToEdge();               // ← then set colors
            SetSystemBarAppearance();
        }

        private void EnableEdgeToEdge()
        {
            var backgroundColor = Android.Graphics.Color.ParseColor("#17171a");
            Window.SetStatusBarColor(backgroundColor);
            Window.SetNavigationBarColor(backgroundColor);

            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                Window.NavigationBarContrastEnforced = false;
                Window.StatusBarContrastEnforced = false; // ← add this
            }
        }

        private void SetSystemBarAppearance()
        {
            var insetsController = WindowCompat.GetInsetsController(Window, Window.DecorView);
            if (insetsController != null)
            {
                // AppearanceLight = false means white icons (for dark backgrounds)
                insetsController.AppearanceLightStatusBars = false;
                insetsController.AppearanceLightNavigationBars = false;
            }
        }

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            FirebaseAuthGoogleImplementation.HandleActivityResultAsync(requestCode, resultCode, data);
        }
    }
}