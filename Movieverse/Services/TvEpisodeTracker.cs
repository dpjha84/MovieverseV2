using Movieverse.Models;

namespace Movieverse.Services;

public sealed record TvEpisodeSnapshot(
    int SeasonNumber,
    int EpisodeNumber,
    string Name,
    DateTime? AirDate);

public static class TvEpisodeTracker
{
    public static WatchableVisualMedia CreateUpdate(
        WatchableVisualMedia show,
        TvEpisodeSnapshot lastEpisode,
        TvEpisodeSnapshot nextEpisode,
        DateTime today)
    {
        var nextDate = nextEpisode?.AirDate?.Date;
        var lastDate = lastEpisode?.AirDate?.Date;

        var episode = nextDate >= today.Date
            ? nextEpisode
            : lastDate >= today.Date.AddDays(-30) && lastDate <= today.Date
                ? lastEpisode
                : null;

        if (episode == null)
            return null;

        var isUpcoming = episode == nextEpisode && nextDate >= today.Date;
        var isSeasonPremiere = episode.SeasonNumber > 1 && episode.EpisodeNumber == 1;
        var updateType = isSeasonPremiere ? "New season" : isUpcoming ? "Upcoming episode" : "New episode";
        var episodeDetails = isSeasonPremiere
            ? $"Season {episode.SeasonNumber} premiere"
            : $"S{episode.SeasonNumber} E{episode.EpisodeNumber}";
        var airDate = episode.AirDate?.ToString("MMM d");

        return new WatchableVisualMedia
        {
            Id = show.Id,
            Name = show.Name,
            Image = show.Image,
            Backdrop = show.Backdrop,
            MediaType = MediaType.Tv,
            ExtraInfo = string.Join(" · ", new[] { updateType, episodeDetails, airDate }
                .Where(value => !string.IsNullOrWhiteSpace(value)))
        };
    }
}
