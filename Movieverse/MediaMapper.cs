namespace Movieverse;

/// <summary>
/// Shared image-URL helpers used by both Extensions and Transformer.
/// Single source of truth for poster / backdrop / profile URL construction.
/// </summary>
internal static class MediaMapper
{
    private static ISettingsService SettingsService
        => App.ServiceProvider.GetRequiredService<ISettingsService>();

    internal static string Img(string path)
        => AppConstants.GetImageSource(
            AppConstants.GetImagePrefix(SettingsService.ImageQuality, "poster"),
            path);

    internal static string ImgOrDefault(string path, string fallback)
        => !string.IsNullOrWhiteSpace(path) ? Img(path) : fallback;

    internal static string Backdrop(string path, bool highRes = false)
        => AppConstants.GetImageSource(
            highRes ? AppConstants.TmdbImageBackdropPrefixHigh
                    : AppConstants.GetImagePrefix(SettingsService.ImageQuality, "backdrop"),
            path);

    internal static string Rating(double voteAverage)
        => voteAverage != 0 ? voteAverage.ToString("0.0") : "";
}