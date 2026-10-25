using System.Text.Json;
using Movieverse.Models;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;

namespace Movieverse.Services;

public sealed record WeeklyRecapActivity(
    DateTime ChangedAt,
    string Action,
    int MediaId,
    MediaType MediaType,
    string Title,
    string Image,
    string Collection);

public interface IWeeklyRecapService
{
    IReadOnlyList<WeeklyRecapActivity> GetRecentListUpdates(DateTime now);
    void RecordListUpdate(string action, WatchableVisualMedia media, string collection);
    Task<bool> SetNotificationsEnabledAsync(bool enabled);
}

public sealed class WeeklyRecapService : IWeeklyRecapService
{
    private const string ActivityStorageKey = "weekly_recap_activity_v1";
    private const int NotificationId = 1_900_001_207;
    private const int MaxStoredActivities = 40;
    private static readonly SemaphoreSlim ActivityLock = new(1, 1);
    private readonly ISettingsService _settingsService;

    public WeeklyRecapService(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public IReadOnlyList<WeeklyRecapActivity> GetRecentListUpdates(DateTime now)
    {
        var cutoff = now.Date.AddDays(-7);
        return ReadActivities()
            .Where(activity => activity.ChangedAt >= cutoff && activity.ChangedAt <= now)
            .OrderByDescending(activity => activity.ChangedAt)
            .ToList();
    }

    public void RecordListUpdate(string action, WatchableVisualMedia media, string collection)
    {
        ArgumentNullException.ThrowIfNull(media);
        if (string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(collection))
            throw new ArgumentException("An action and collection are required to track a list update.");

        ActivityLock.Wait();
        try
        {
            var activities = ReadActivities();
            activities.Add(new WeeklyRecapActivity(
                DateTime.Now,
                action,
                media.Id,
                media.MediaType,
                media.Name,
                media.Image,
                collection));
            activities = activities
                .OrderByDescending(activity => activity.ChangedAt)
                .Take(MaxStoredActivities)
                .ToList();
            Preferences.Default.Set(ActivityStorageKey, JsonSerializer.Serialize(activities));
        }
        finally
        {
            ActivityLock.Release();
        }
    }

    public async Task<bool> SetNotificationsEnabledAsync(bool enabled)
    {
        if (!enabled)
        {
            LocalNotificationCenter.Current.Cancel(NotificationId);
            _settingsService.WeeklyRecapNotificationsEnabled = false;
            return false;
        }

        if (!await LocalNotificationCenter.Current.AreNotificationsEnabled() &&
            !await LocalNotificationCenter.Current.RequestNotificationPermission())
            return false;

        var request = new NotificationRequest
        {
            NotificationId = NotificationId,
            Title = "Your Movieverse week is ready",
            Description = "See upcoming releases and what changed in your lists.",
            ReturningData = "weekly-recap",
            Android =
            {
                ChannelId = "release-reminders"
            },
            Schedule =
            {
                NotifyTime = GetNextMondayAtNine(DateTimeOffset.Now),
                RepeatType = NotificationRepeat.Weekly,
                Android =
                {
                    ScheduleMode = AndroidScheduleMode.InexactAllowWhileIdle
                }
            }
        };

        await LocalNotificationCenter.Current.Show(request);
        _settingsService.WeeklyRecapNotificationsEnabled = true;
        return true;
    }

    public static DateTimeOffset GetNextMondayAtNine(DateTimeOffset now)
    {
        var daysUntilMonday = ((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
        var next = now.Date.AddDays(daysUntilMonday).AddHours(9);
        if (next <= now.LocalDateTime)
            next = next.AddDays(7);
        return new DateTimeOffset(DateTime.SpecifyKind(next, DateTimeKind.Local));
    }

    private static List<WeeklyRecapActivity> ReadActivities()
    {
        var json = Preferences.Default.Get(ActivityStorageKey, string.Empty);
        return string.IsNullOrWhiteSpace(json)
            ? new List<WeeklyRecapActivity>()
            : JsonSerializer.Deserialize<List<WeeklyRecapActivity>>(json)
              ?? new List<WeeklyRecapActivity>();
    }
}
