using System.Globalization;
using Movieverse.Models;

namespace Movieverse.Services;

public sealed class RecommendationCandidate
{
    public WatchableVisualMedia Media { get; init; }
    public HashSet<int> FavoritePersonIds { get; init; } = new();
    public HashSet<string> FavoritePersonNames { get; init; } = new(StringComparer.Ordinal);
}

public static class RecommendationRanker
{
    public static List<WatchableVisualMedia> Rank(
        IEnumerable<RecommendationCandidate> candidates,
        IReadOnlySet<string> watchedKeys,
        IReadOnlySet<string> watchlistKeys,
        IReadOnlySet<int> preferredGenreIds,
        IReadOnlySet<int> providerIds,
        IReadOnlySet<string> dismissedKeys,
        int limit = 10)
    {
        return candidates
            .Where(candidate => candidate?.Media is { Id: > 0 } media
                && media.MediaType is MediaType.Movie or MediaType.Tv
                && !watchedKeys.Contains(Key(media))
                && !watchlistKeys.Contains(Key(media))
                && !dismissedKeys.Contains(Key(media))
                && (providerIds.Count == 0 || providerIds.Contains(media.TopProviderId)))
            .Select(candidate =>
            {
                var item = candidate.Media;
                var favoriteMatch = candidate.FavoritePersonIds.Count > 0;
                var genreMatches = (item.GenreIds ?? new List<int>()).Count(preferredGenreIds.Contains);
                var providerMatch = providerIds.Contains(item.TopProviderId);
                var score = (favoriteMatch ? 100d : 0d) + genreMatches * 10d + (providerMatch ? 5d : 0d);
                if (double.TryParse(item.TmdbRating, NumberStyles.Number, CultureInfo.InvariantCulture, out var rating))
                    score += rating;

                item.RecommendationReason = GetRecommendationReason(
                    item,
                    candidate,
                    favoriteMatch,
                    genreMatches,
                    providerMatch,
                    preferredGenreIds);
                return (Item: item, Score: score);
            })
            .GroupBy(result => Key(result.Item), StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(result => result.Score).First())
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Item.Name, StringComparer.CurrentCultureIgnoreCase)
            .Take(Math.Max(0, limit))
            .Select(result => result.Item)
            .ToList();
    }

    public static string Key(WatchableVisualMedia item) => $"{(int)item.MediaType}:{item.Id}";

    private static string GetRecommendationReason(
        WatchableVisualMedia item,
        RecommendationCandidate candidate,
        bool favoriteMatch,
        int genreMatches,
        bool providerMatch,
        IReadOnlySet<int> preferredGenreIds)
    {
        if (favoriteMatch)
        {
            var personName = candidate.FavoritePersonNames.FirstOrDefault();
            return string.IsNullOrWhiteSpace(personName)
                ? "Because you follow a favorite person"
                : $"Because you follow {personName}";
        }

        if (genreMatches > 0)
        {
            var genres = (item.GenreIds ?? new List<int>())
                .Where(preferredGenreIds.Contains)
                .Distinct()
                .Take(2)
                .Select(GetGenreName)
                .ToList();
            return $"Matches your {string.Join(" & ", genres)} taste";
        }

        if (providerMatch && !string.IsNullOrWhiteSpace(item.TopProviderName))
            return $"Available on {item.TopProviderName}";

        if (double.TryParse(item.TmdbRating, NumberStyles.Number, CultureInfo.InvariantCulture, out var rating))
            return $"Popular {GetMediaLabel(item.MediaType)} · {rating:0.0}/10";

        return $"Trending {GetMediaLabel(item.MediaType)}";
    }

    private static string GetMediaLabel(MediaType mediaType) =>
        mediaType == MediaType.Tv ? "TV" : "movie";

    private static string GetGenreName(int genreId) => genreId switch
    {
        12 => "Adventure",
        14 => "Fantasy",
        16 => "Animation",
        18 => "Drama",
        27 => "Horror",
        28 => "Action",
        35 => "Comedy",
        36 => "History",
        37 => "Western",
        53 => "Thriller",
        80 => "Crime",
        99 => "Documentary",
        878 => "Sci-Fi",
        9648 => "Mystery",
        10402 => "Music",
        10749 => "Romance",
        10751 => "Family",
        10752 => "War",
        10759 => "Action & Adventure",
        10762 => "Kids",
        10763 => "News",
        10764 => "Reality",
        10765 => "Sci-Fi & Fantasy",
        10766 => "Soap",
        10767 => "Talk",
        10768 => "War & Politics",
        10770 => "TV movie",
        _ => "genres"
    };
}

public sealed class PersonalizedPicksService
{
    private const string DismissedPicksKey = "dismissed_personalized_picks_v1";

    public IReadOnlySet<string> GetDismissedKeys()
    {
        var stored = Preferences.Default.Get(DismissedPicksKey, string.Empty);
        return stored.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.Ordinal);
    }

    public void Dismiss(WatchableVisualMedia media)
    {
        if (media == null || media.Id <= 0)
            return;

        var dismissed = GetDismissedKeys().ToHashSet(StringComparer.Ordinal);
        dismissed.Add(RecommendationRanker.Key(media));
        Preferences.Default.Set(DismissedPicksKey, string.Join(",", dismissed));
    }
}

public sealed class PersonalizedPicksAnalytics
{
    public void TrackSaved(MediaType mediaType) => TrackEvent("personalized_pick_saved", mediaType);
    public void TrackDetailVisit(MediaType mediaType) => TrackEvent("personalized_pick_detail_view", mediaType);

    private static void TrackEvent(string eventName, MediaType mediaType)
    {
#if ANDROID
        Plugin.Firebase.Analytics.CrossFirebaseAnalytics.Current.LogEvent(
            eventName,
            ("media_type", mediaType == MediaType.Tv ? "tv" : "movie"));
#endif
    }
}
