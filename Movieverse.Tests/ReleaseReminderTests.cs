using Movieverse.Models;

namespace Movieverse.Tests;

public class ReleaseReminderTests
{
    [Theory]
    [InlineData(MediaType.Movie, 42, 42)]
    [InlineData(MediaType.Tv, 42, 1_000_000_042)]
    public void NotificationId_IsStableAndMediaSpecific(MediaType mediaType, int mediaId, int expected)
    {
        Assert.Equal(expected, ReleaseReminder.CreateNotificationId(mediaId, mediaType));
    }

    [Fact]
    public void TryGetNotificationTime_SchedulesAtNineLocalTimeOnReleaseDate()
    {
        var now = LocalTime(2027, 4, 10, 8, 0);
        var releaseDate = new DateTime(2027, 4, 12);

        var found = ReleaseReminder.TryGetNotificationTime(releaseDate, now, out var notifyTime);

        Assert.True(found);
        Assert.Equal(LocalTime(2027, 4, 12, 9, 0), notifyTime);
    }

    [Fact]
    public void TryGetNotificationTime_SameDayAfterNineSchedulesSoon()
    {
        var now = LocalTime(2027, 4, 10, 10, 0);
        var releaseDate = new DateTime(2027, 4, 10);

        var found = ReleaseReminder.TryGetNotificationTime(releaseDate, now, out var notifyTime);

        Assert.True(found);
        Assert.Equal(now.AddMinutes(1), notifyTime);
    }

    [Fact]
    public void TryGetNotificationTime_RejectsPastReleaseDate()
    {
        var now = LocalTime(2027, 4, 10, 8, 0);
        var releaseDate = new DateTime(2027, 4, 9);

        Assert.False(ReleaseReminder.TryGetNotificationTime(releaseDate, now, out _));
    }

    [Theory]
    [InlineData(MediaType.Movie)]
    [InlineData(MediaType.Tv)]
    public void TryGetMediaType_ParsesReminderPayload(MediaType expected)
    {
        var returningData = $"release-reminder|{(int)expected}|42";

        Assert.True(ReleaseReminder.TryGetMediaType(returningData, out var actual));
        Assert.Equal(expected, actual);
    }

    private static DateTimeOffset LocalTime(int year, int month, int day, int hour, int minute) =>
        new(DateTime.SpecifyKind(
            new DateTime(year, month, day, hour, minute, 0),
            DateTimeKind.Local));
}
