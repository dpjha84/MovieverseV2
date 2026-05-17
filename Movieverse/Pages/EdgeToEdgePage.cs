// Pages/EdgeToEdgePage.cs
namespace Movieverse.Pages
{
    public class EdgeToEdgePage : ContentPage
    {
        protected override void OnAppearing()
        {
            base.OnAppearing();
            AdjustForEdgeToEdge();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
#if ANDROID
            this.Padding = new Thickness(0);
#endif
        }

        private void AdjustForEdgeToEdge()
        {
#if ANDROID
            try
            {
                var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
                if (activity?.Window == null) return;

                var insets = AndroidX.Core.View.ViewCompat.GetRootWindowInsets(
                    activity.Window.DecorView);
                if (insets == null) return;

                var density = activity.Resources?.DisplayMetrics?.Density ?? 1.0f;

                var statusBarPx = insets
                    .GetInsets(AndroidX.Core.View.WindowInsetsCompat.Type.StatusBars()).Top;
                var statusBarDp = statusBarPx / density;

                this.Padding = new Thickness(0, -statusBarDp, 0, 0);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[E2E] error: {ex.Message}");
            }
#endif
        }
    }
}