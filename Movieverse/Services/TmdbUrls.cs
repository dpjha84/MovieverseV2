namespace Movieverse.Services;

public static class TmdbUrls
{
    public const string Trending = "3/trending/movie/week?language=en-US";
    public const string NetflixOriginals = "3/discover/tv?language=en-US&with_networks=213";
    public const string AmazonPrimeOriginals = "3/discover/tv?language=en-US&with_networks=1024";

    public const string Action = "3/discover/movie?language=en-US&with_genres=28";
    public static string AiringTodayTVShows = "3/tv/airing_today?language=en-US";
    public static string OnTheAirTVShows = "3/tv/on_the_air?language=en-US&watch_region=IN";
    public static string PopularTVShows = "3/tv/popular?language=en-US";
    public static string TopRatedTVShows = "3/tv/top_rated?language=en-US";

    public static string Trailers(int movieId)
    {
        return $"3/movie/{movieId}/videos?language=en-US";
    }

    public static string SeriesTrailers(int movieId)
    {
        return $"3/tv/{movieId}/videos?language=en-US";
    }

    public static string SeriesDetail(int seriesId)
    {
        return $"3/tv/{seriesId}?language=en-US";
    }
}