using System.Text.Json;
using Movieverse.Models;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;

namespace Movieverse.Services;

public interface IReleaseReminderService
{
    Task<IReadOnlyList<ReleaseReminder>> GetRemindersAsync();
    Task<bool> IsScheduledAsync(int mediaId, MediaType mediaType);
    Task AddAsync(ReleaseReminder reminder);
    Task RemoveAsync(int mediaId, MediaType mediaType);
    Task<bool> RequestNotificationPermissionAsync();
}

public sealed class ReleaseReminderService : IReleaseReminderService
{
    private const string StorageKey = "release_reminders_v1";
    private static readonly SemaphoreSlim StorageLock = new(1, 1);

    public async Task<IReadOnlyList<ReleaseReminder>> GetRemindersAsync()
    {
        await StorageLock.WaitAsync();
        try
        {
            var reminders = ReadReminders();
            var expired = reminders
                .Where(reminder => reminder.ReleaseDate.Date < DateTime.Today)
                .ToList();

            if (expired.Count == 0)
                return reminders.OrderBy(reminder => reminder.ReleaseDate).ToList();

            foreach (var reminder in expired)
                LocalNotificationCenter.Current.Cancel(reminder.NotificationId);

            reminders.RemoveAll(reminder => reminder.ReleaseDate.Date < DateTime.Today);
            SaveReminders(reminders);
            return reminders.OrderBy(reminder => reminder.ReleaseDate).ToList();
        }
        finally
        {
            StorageLock.Release();
        }
    }

    public async Task<bool> IsScheduledAsync(int mediaId, MediaType mediaType)
    {
        var notificationId = ReleaseReminder.CreateNotificationId(mediaId, mediaType);
        var reminders = await GetRemindersAsync();
        return reminders.Any(reminder => reminder.NotificationId == notificationId);
    }

    public async Task AddAsync(ReleaseReminder reminder)
    {
        ArgumentNullException.ThrowIfNull(reminder);
        if (string.IsNullOrWhiteSpace(reminder.Title))
            throw new ArgumentException("A title is required for a release reminder.", nameof(reminder));

        if (!ReleaseReminder.TryGetNotificationTime(
                reminder.ReleaseDate,
                DateTimeOffset.Now,
                out var notifyTime))
            throw new ArgumentException("The release date must be today or in the future.", nameof(reminder));

        if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
            throw new InvalidOperationException("Notification permission is not enabled.");

        var request = new NotificationRequest
        {
            NotificationId = reminder.NotificationId,
            Title = $"Coming soon: {reminder.Title}",
            Description = $"Today is the release date for {reminder.Title}.",
            ReturningData = reminder.ReturningData,
            Android =
            {
                ChannelId = "release-reminders"
            },
            Schedule =
            {
                NotifyTime = notifyTime,
                RepeatType = NotificationRepeat.No,
                Android =
                {
                    ScheduleMode = AndroidScheduleMode.InexactAllowWhileIdle
                }
            }
        };

        await StorageLock.WaitAsync();
        try
        {
            var reminders = ReadReminders();
            await LocalNotificationCenter.Current.Show(request);

            reminders.RemoveAll(existing =>
                existing.MediaId == reminder.MediaId && existing.MediaType == reminder.MediaType);
            reminders.Add(reminder);

            try
            {
                SaveReminders(reminders);
            }
            catch
            {
                LocalNotificationCenter.Current.Cancel(reminder.NotificationId);
                throw;
            }
        }
        finally
        {
            StorageLock.Release();
        }
    }

    public async Task RemoveAsync(int mediaId, MediaType mediaType)
    {
        var notificationId = ReleaseReminder.CreateNotificationId(mediaId, mediaType);

        await StorageLock.WaitAsync();
        try
        {
            var reminders = ReadReminders();
            LocalNotificationCenter.Current.Cancel(notificationId);
            reminders.RemoveAll(reminder =>
                reminder.MediaId == mediaId && reminder.MediaType == mediaType);
            SaveReminders(reminders);
        }
        finally
        {
            StorageLock.Release();
        }
    }

    public async Task<bool> RequestNotificationPermissionAsync()
    {
        if (await LocalNotificationCenter.Current.AreNotificationsEnabled())
            return true;

        return await LocalNotificationCenter.Current.RequestNotificationPermission();
    }

    private static List<ReleaseReminder> ReadReminders()
    {
        var json = Preferences.Default.Get(StorageKey, string.Empty);
        return string.IsNullOrWhiteSpace(json)
            ? new List<ReleaseReminder>()
            : JsonSerializer.Deserialize<List<ReleaseReminder>>(json)
              ?? new List<ReleaseReminder>();
    }

    private static void SaveReminders(List<ReleaseReminder> reminders) =>
        Preferences.Default.Set(StorageKey, JsonSerializer.Serialize(reminders));
}

public sealed class ReleaseReminderAnalytics
{
    public void TrackOptIn(MediaType mediaType) =>
        TrackEvent("release_reminder_opt_in", mediaType);

    public void TrackOptOut(MediaType mediaType) =>
        TrackEvent("release_reminder_opt_out", mediaType);

    public void TrackReturnVisit(MediaType mediaType) =>
        TrackEvent("release_reminder_return_visit", mediaType);

    private static void TrackEvent(string eventName, MediaType mediaType)
    {
#if ANDROID
        Plugin.Firebase.Analytics.CrossFirebaseAnalytics.Current.LogEvent(
            eventName,
            ("media_type", mediaType == MediaType.Tv ? "tv" : "movie"));
#endif
    }
}
