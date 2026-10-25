using Movieverse.Models;
using Movieverse.Services;

namespace Movieverse.Tests;

public class TvEpisodeTrackerTests
{
    [Fact]
    public void CreateUpdate_ReportsUpcomingSeasonPremiere()
    {
        var show = Show();

        var update = TvEpisodeTracker.CreateUpdate(
            show,
            new TvEpisodeSnapshot(1, 8, "Finale", DateTime.Today.AddDays(-7)),
            new TvEpisodeSnapshot(2, 1, "Premiere", DateTime.Today.AddDays(14)),
            DateTime.Today);

        Assert.NotNull(update);
        Assert.Equal(MediaType.Tv, update.MediaType);
        Assert.Equal(show.Id, update.Id);
        Assert.Contains("New season", update.ExtraInfo);
        Assert.Contains("Season 2 premiere", update.ExtraInfo);
    }

    [Fact]
    public void CreateUpdate_ReportsRecentlyAiredEpisodeWhenThereIsNoUpcomingEpisode()
    {
        var update = TvEpisodeTracker.CreateUpdate(
            Show(),
            new TvEpisodeSnapshot(3, 4, "Aired episode", DateTime.Today.AddDays(-10)),
            null,
            DateTime.Today);

        Assert.NotNull(update);
        Assert.Contains("New episode", update.ExtraInfo);
        Assert.Contains("S3 E4", update.ExtraInfo);
    }

    [Fact]
    public void CreateUpdate_IgnoresOldEpisodesAndPastNextAirDates()
    {
        var update = TvEpisodeTracker.CreateUpdate(
            Show(),
            new TvEpisodeSnapshot(1, 1, "Old episode", DateTime.Today.AddDays(-31)),
            new TvEpisodeSnapshot(1, 2, "Past episode", DateTime.Today.AddDays(-1)),
            DateTime.Today);

        Assert.Null(update);
    }

    private static WatchableVisualMedia Show() => new()
    {
        Id = 42,
        Name = "Example show",
        MediaType = MediaType.Tv,
        Image = "poster.jpg",
        Backdrop = "backdrop.jpg"
    };
}
