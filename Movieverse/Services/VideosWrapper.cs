namespace Movieverse.Services;

public class VideosWrapper
{
    public int id { get; set; }
    public Video[] results { get; set; }

    public static Func<TMDbLib.Objects.General.Video, bool> FilterTrailerTeasers => v =>
        v.Site == "Youtube"
        && (v.Type.Equals("Teaser", StringComparison.OrdinalIgnoreCase) ||
            v.Type.Equals("Trailer", StringComparison.OrdinalIgnoreCase));
}