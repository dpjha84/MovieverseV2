namespace Movieverse;

/// <summary>
/// Shared image-URL helpers used by both Extensions and Transformer.
/// Single source of truth for poster / backdrop / profile URL construction.
/// </summary>
internal static class MediaMapper
{
    internal static string Img(ImageType type, string path)
        => AppConstants.GetImageSource(AppConstants.GetImagePrefix(type), path);

    internal static string ImgOrDefault(ImageType type, string path, string fallback)
        => !string.IsNullOrWhiteSpace(path) ? Img(type, path) : fallback;

    /// <summary>
    /// List cards → w1280 (highRes: false, default)
    /// Detail pages → original (highRes: true)
    /// </summary>
    internal static string Backdrop(string path, bool highRes = false)
        => AppConstants.GetImageSource(
            highRes ? AppConstants.TmdbImageBackdropPrefixHigh     // original
                    : AppConstants.TmdbImageBackdropPrefix,  // w1280
            path);

    internal static string Rating(double voteAverage)
        => voteAverage != 0 ? voteAverage.ToString("0.0") : "";
}