using Movieverse.Models;
using Movieverse.Services;

namespace Movieverse.Tests;

public class PersonalizedPicksTests
{
    [Fact]
    public void Rank_PrioritizesFavoritePeopleAndTasteMatches()
    {
        var favoritePick = Candidate(1, genres: new[] { 28 }, favoritePersonId: 44, favoritePersonName: "Ava Star");
        var genrePick = Candidate(2, genres: new[] { 28 });
        var unrelated = Candidate(3, genres: new[] { 35 });

        var result = RecommendationRanker.Rank(
            new[] { unrelated, genrePick, favoritePick },
            new HashSet<string>(),
            new HashSet<string>(),
            new HashSet<int> { 28 },
            new HashSet<int>(),
            new HashSet<string>());

        Assert.Equal(new[] { 1, 2, 3 }, result.Select(item => item.Id));
        Assert.Equal("Because you follow Ava Star", result[0].RecommendationReason);
        Assert.Equal("Matches your Action taste", result[1].RecommendationReason);
    }

    [Fact]
    public void Rank_ProvidesSpecificReasonsForEachRecommendation()
    {
        var actionPick = Candidate(1, genres: new[] { 28 }, providerId: 8);
        var comedyPick = Candidate(2, genres: new[] { 35 }, providerId: 8);
        var servicePick = Candidate(3, providerId: 8, providerName: "Netflix");

        var result = RecommendationRanker.Rank(
            new[] { actionPick, comedyPick, servicePick },
            new HashSet<string>(),
            new HashSet<string>(),
            new HashSet<int> { 28, 35 },
            new HashSet<int> { 8 },
            new HashSet<string>());

        Assert.Equal("Matches your Action taste", result.Single(item => item.Id == 1).RecommendationReason);
        Assert.Equal("Matches your Comedy taste", result.Single(item => item.Id == 2).RecommendationReason);
        Assert.Equal("Available on Netflix", result.Single(item => item.Id == 3).RecommendationReason);
    }

    [Fact]
    public void Rank_ExcludesWatchedSavedDismissedAndUnselectedServices()
    {
        var watched = Candidate(1);
        var saved = Candidate(2);
        var dismissed = Candidate(3);
        var otherService = Candidate(4, providerId: 119);
        var selectedService = Candidate(5, providerId: 8);
        var dismissedKeys = new HashSet<string> { RecommendationRanker.Key(dismissed.Media) };

        var result = RecommendationRanker.Rank(
            new[] { watched, saved, dismissed, otherService, selectedService },
            new HashSet<string> { RecommendationRanker.Key(watched.Media) },
            new HashSet<string> { RecommendationRanker.Key(saved.Media) },
            new HashSet<int>(),
            new HashSet<int> { 8 },
            dismissedKeys);

        Assert.Equal(new[] { 5 }, result.Select(item => item.Id));
    }

    [Fact]
    public void Rank_DoesNotRequireAProviderWhenNoServicesAreSelected()
    {
        var item = Candidate(1);

        var result = RecommendationRanker.Rank(
            new[] { item },
            new HashSet<string>(),
            new HashSet<string>(),
            new HashSet<int>(),
            new HashSet<int>(),
            new HashSet<string>());

        Assert.Single(result);
    }

    private static RecommendationCandidate Candidate(
        int id,
        int[] genres = null,
        int? favoritePersonId = null,
        int providerId = 0,
        string favoritePersonName = null,
        string providerName = null)
    {
        var candidate = new RecommendationCandidate
        {
            Media = new WatchableVisualMedia
            {
                Id = id,
                Name = $"Pick {id}",
                MediaType = MediaType.Movie,
                GenreIds = genres?.ToList() ?? new List<int>(),
                TopProviderId = providerId,
                TopProviderName = providerName,
                TmdbRating = "7.0"
            }
        };
        if (favoritePersonId.HasValue)
            candidate.FavoritePersonIds.Add(favoritePersonId.Value);
        if (!string.IsNullOrWhiteSpace(favoritePersonName))
            candidate.FavoritePersonNames.Add(favoritePersonName);
        return candidate;
    }
}
