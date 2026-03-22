namespace Movieverse.Services
{
    public interface IInAppReviewService
    {
        Task RequestReviewAsync();
        Task OpenPlayStoreRatingAsync();
    }
}
