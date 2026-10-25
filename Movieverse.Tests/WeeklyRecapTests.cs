using Movieverse.Services;

namespace Movieverse.Tests;

public class WeeklyRecapTests
{
    [Theory]
    [InlineData(2026, 10, 25, 14, 0, 2026, 10, 26, 9)]
    [InlineData(2026, 10, 26, 8, 0, 2026, 10, 26, 9)]
    [InlineData(2026, 10, 26, 9, 0, 2026, 11, 2, 9)]
    [InlineData(2026, 10, 26, 15, 0, 2026, 11, 2, 9)]
    public void GetNextMondayAtNine_ReturnsNextFutureMondayAtNine(
        int nowYear,
        int nowMonth,
        int nowDay,
        int nowHour,
        int nowMinute,
        int expectedYear,
        int expectedMonth,
        int expectedDay,
        int expectedHour)
    {
        var now = new DateTimeOffset(
            nowYear, nowMonth, nowDay, nowHour, nowMinute, 0, TimeZoneInfo.Local.GetUtcOffset(
                new DateTime(nowYear, nowMonth, nowDay, nowHour, nowMinute, 0)));

        var scheduled = WeeklyRecapService.GetNextMondayAtNine(now);

        Assert.Equal(expectedYear, scheduled.Year);
        Assert.Equal(expectedMonth, scheduled.Month);
        Assert.Equal(expectedDay, scheduled.Day);
        Assert.Equal(expectedHour, scheduled.Hour);
        Assert.Equal(0, scheduled.Minute);
        Assert.True(scheduled > now);
    }
}
