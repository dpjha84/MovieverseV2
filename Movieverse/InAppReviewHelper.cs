namespace Movieverse
{
    /// <summary>
    /// Manages when to show the in-app review prompt.
    /// Tracks app opens and only requests review after enough usage
    /// to avoid prompting new users too early.
    /// </summary>
    public static class InAppReviewHelper
    {
        private const string AppOpenCountKey = "app_open_count";
        private const string LastReviewRequestKey = "last_review_request";
        private const int MinAppOpensBeforeReview = 5;
        private const int MinDaysBetweenRequests = 15;

        /// <summary>
        /// Call this on app startup (e.g. in LoadingPageModel).
        /// Increments open count and requests review if conditions are met.
        /// </summary>
        public static async Task OnAppOpenedAsync(IInAppReviewService reviewService)
        {
            try
            {
                var openCount = Preferences.Get(AppOpenCountKey, 0) + 1;
                Preferences.Set(AppOpenCountKey, openCount);

                if (ShouldRequestReview(openCount))
                {
                    Preferences.Set(LastReviewRequestKey, DateTime.UtcNow.Ticks);
                    await reviewService.RequestReviewAsync();
                }
            }
            catch (Exception ex)
            {
                SentryHelper.SendException(ex);
            }
        }

        /// <summary>
        /// Call this after a user completes a positive action
        /// (e.g. adds a movie to watchlist, rates a movie).
        /// This is the best time to ask for a review.
        /// </summary>
        public static async Task OnPositiveUserActionAsync(IInAppReviewService reviewService)
        {
            try
            {
                var openCount = Preferences.Get(AppOpenCountKey, 0);

                if (ShouldRequestReview(openCount))
                {
                    Preferences.Set(LastReviewRequestKey, DateTime.UtcNow.Ticks);
                    await reviewService.RequestReviewAsync();
                }
            }
            catch (Exception ex)
            {
                SentryHelper.SendException(ex);
            }
        }

        private static bool ShouldRequestReview(int openCount)
        {
            // Must have opened app at least N times
            if (openCount < MinAppOpensBeforeReview)
                return false;

            // Must not have requested review recently
            var lastRequestTicks = Preferences.Get(LastReviewRequestKey, 0L);
            if (lastRequestTicks > 0)
            {
                var lastRequest = new DateTime(lastRequestTicks, DateTimeKind.Utc);
                if ((DateTime.UtcNow - lastRequest).TotalDays < MinDaysBetweenRequests)
                    return false;
            }

            return true;
        }
    }
}
