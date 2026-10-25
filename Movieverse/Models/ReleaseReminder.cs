using Movieverse.Models;

namespace Movieverse.Models;

public sealed record ReleaseReminder(
    int MediaId,
    MediaType MediaType,
    string Title,
    DateTime ReleaseDate,
    string Image,
    string Backdrop)
{
    private const string ReturnDataPrefix = "release-reminder|";

    public int NotificationId => CreateNotificationId(MediaId, MediaType);

    public string ReturningData => $"{ReturnDataPrefix}{(int)MediaType}|{MediaId}";

    public static int CreateNotificationId(int mediaId, MediaType mediaType)
    {
        if (mediaId <= 0)
            throw new ArgumentOutOfRangeException(nameof(mediaId));

        return mediaType switch
        {
            MediaType.Movie => mediaId,
            MediaType.Tv => checked(1_000_000_000 + mediaId),
            _ => throw new ArgumentOutOfRangeException(nameof(mediaType))
        };
    }

    public static bool TryGetNotificationTime(
        DateTime releaseDate,
        DateTimeOffset now,
        out DateTimeOffset notificationTime)
    {
        notificationTime = default;

        if (releaseDate.Date < now.LocalDateTime.Date)
            return false;

        var localReleaseTime = DateTime.SpecifyKind(
            releaseDate.Date.AddHours(9),
            DateTimeKind.Local);
        notificationTime = new DateTimeOffset(localReleaseTime);

        if (notificationTime <= now)
            notificationTime = now.AddMinutes(1);

        return true;
    }

    public static bool TryGetMediaType(string returningData, out MediaType mediaType)
    {
        mediaType = default;
        if (string.IsNullOrWhiteSpace(returningData) ||
            !returningData.StartsWith(ReturnDataPrefix, StringComparison.Ordinal))
            return false;

        var parts = returningData.Split('|');
        if (parts.Length != 3 ||
            !int.TryParse(parts[1], out var mediaTypeValue) ||
            !Enum.IsDefined(typeof(MediaType), mediaTypeValue) ||
            !int.TryParse(parts[2], out var mediaId) ||
            mediaId <= 0)
            return false;

        mediaType = (MediaType)mediaTypeValue;
        return mediaType is MediaType.Movie or MediaType.Tv;
    }
}
