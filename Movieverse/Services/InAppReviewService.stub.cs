namespace Movieverse.Services
{
    // Stub implementation for non-Android platforms (iOS, Windows, etc.)
    public class InAppReviewService : IInAppReviewService
    {
        public Task OpenPlayStoreRatingAsync()
        {
            return Task.CompletedTask;
        }

        public Task RequestReviewAsync()
        {
            return Task.CompletedTask;
        }
    }
}
