using Android.App;
using Xamarin.Google.Android.Play.Core.Review;
using Task = System.Threading.Tasks.Task;

namespace Movieverse.Platforms.Android;

public class InAppReviewService : IInAppReviewService
{
    private readonly IReviewManager _reviewManager;

    public InAppReviewService()
    {
        var context = global::Android.App.Application.Context;

#if DEBUG
        _reviewManager = new Xamarin.Google.Android.Play.Core.Review.Testing.FakeReviewManager(context);
#else
        _reviewManager = ReviewManagerFactory.Create(context);
#endif
    }

    /// <summary>
    /// Attempts to show the native Google Play in-app review dialog.
    /// Best used for automatic triggers after a positive user action.
    /// </summary>
    public async Task RequestReviewAsync()
    {
        try
        {
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            if (activity == null) return;

            var requestTask = _reviewManager.RequestReviewFlow();

            while (!requestTask.IsComplete)
            {
                await Task.Delay(100);
            }

            if (requestTask.IsSuccessful)
            {
                var result = requestTask.GetResult(Java.Lang.Class.FromType(typeof(ReviewInfo)));
                var reviewInfo = (ReviewInfo)result;

                var launchTask = _reviewManager.LaunchReviewFlow(activity, reviewInfo);

                while (!launchTask.IsComplete)
                {
                    await Task.Delay(100);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"In-App Review Error: {ex.Message}");
        }
    }

    /// <summary>
    /// Deep-links directly to the Play Store app page.
    /// Best used for manual "Rate Us" buttons in Settings.
    /// </summary>
    public async Task OpenPlayStoreRatingAsync()
    {
        try
        {
            // Gets your package name automatically (com.dpjha.moviebuddy)
            var packageName = AppInfo.PackageName;

            // Try to open the native Play Store app first
            bool opened = await Launcher.Default.OpenAsync($"market://details?id={packageName}");

            if (!opened)
            {
                // Fallback to web browser if Play Store app is not installed
                await Launcher.Default.OpenAsync($"https://play.google.com{packageName}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Store Link Error: {ex.Message}");
        }
    }
}
