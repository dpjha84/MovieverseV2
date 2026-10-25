using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Models;
using Newtonsoft.Json;
using TMDbLib.Client;
using TMDbLib.Objects.General;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.TvShows;
using Cast = TMDbLib.Objects.Movies.Cast;
using MediaType = Movieverse.Models.MediaType;
using TMovie = TMDbLib.Objects.Search.SearchMovie;

namespace Movieverse;

public static class Extensions
{
    private static readonly Random rng = new();

    // ── Image helpers — thin delegation to shared MediaMapper ──────────────────
    private static string Img(ImageType t, string p) => MediaMapper.Img(p);
    private static string ImgOrDefault(ImageType t, string p, string fb) => MediaMapper.ImgOrDefault(p, fb);
    private static string Backdrop(string p, bool highRes = false) => MediaMapper.Backdrop(p, highRes);
    private static string Rating(double v) => MediaMapper.Rating(v);

    // ── Shuffle / Lazy / Messenger ─────────────────────────────────────────────

    public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
    {
        var list = source.ToList();
        try
        {
            var n = list.Count;
            while (n > 1)
            {
                n--;
                var k = rng.Next(n + 1);
                (list[k], list[n]) = (list[n], list[k]);
            }
        }
        catch (Exception)
        {
            Console.WriteLine("Error in Shuffle!");
        }
        return list;
    }

    public static TaskAwaiter<T> GetAwaiter<T>(this Lazy<Task<T>> asyncTask)
        => asyncTask.Value.GetAwaiter();

    public static void SafeRegister<T>(this WeakReferenceMessenger messenger, object recipient,
        MessageHandler<object, T> handler) where T : class
    {
        if (WeakReferenceMessenger.Default.IsRegistered<T>(recipient)) return;
        WeakReferenceMessenger.Default.Register<T>(recipient,
            (o, m) => MainThread.BeginInvokeOnMainThread(() => handler?.Invoke(o, m)));
    }

    // ── SearchContainer<T> wrappers ────────────────────────────────────────────

    public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<TMovie> container, bool showDescription = false, bool highResBackdrop = false)
        => container.Results.ToMediaList(showDescription, highResBackdrop);

    public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<SearchPerson> container)
        => container.Results.ToMediaList();

    public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<SearchTv> container, bool showDescription = false, bool highResBackdrop = false)
        => container.Results.ToMediaList(showDescription, highResBackdrop);

    // ── Core ToMediaList overloads ─────────────────────────────────────────────

    public static List<WatchableVisualMedia> ToMediaList(this IEnumerable<TMovie> container, bool showDescription = false, bool highResBackdrop = false)
        => container.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Movie,
            Name = x.Title ?? x.OriginalTitle,
            Image = Img(ImageType.Poster, x.PosterPath),
            Backdrop = Backdrop(x.BackdropPath, highResBackdrop),
            TmdbRating = Rating(x.VoteAverage),
            GenreIds = x.GenreIds ?? new List<int>(),
            ExtraInfo = showDescription && x.ReleaseDate.HasValue
                ? x.ReleaseDate.Value.ToString("dd-MMM-yyyy") : ""
        }).ToList();

    public static List<WatchableVisualMedia> ToMediaList(this IEnumerable<SearchTv> input, bool showDescription = false, bool highResBackdrop = false)
        => input.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Tv,
            Name = x.Name,
            SeriesName = x.Name,
            Image = Img(ImageType.Poster, x.PosterPath),
            Backdrop = Backdrop(x.BackdropPath, highResBackdrop),
            TmdbRating = Rating(x.VoteAverage),
            GenreIds = x.GenreIds ?? new List<int>(),
            ExtraInfo = showDescription && x.FirstAirDate.HasValue
                ? x.FirstAirDate.Value.Year.ToString("dd-MMM-yyyy") : ""
        }).ToList();

    public static List<WatchableVisualMedia> ToMediaList(this IEnumerable<SearchPerson> input)
        => input.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = Img(ImageType.Profile, x.ProfilePath),
            TmdbRating = ""
        }).ToList();

    public static List<WatchableVisualMedia> ToMediaList(this List<Cast> media)
        => media.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = ImgOrDefault(ImageType.Profile, x.ProfilePath, "user"),
            ExtraInfo = x.Character
        }).ToList();

    public static List<WatchableVisualMedia> ToMediaList(this List<TMDbLib.Objects.General.Crew> media)
        => media.OrderByDescending(x => x.Popularity).Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = ImgOrDefault(ImageType.Profile, x.ProfilePath, "user"),
            ExtraInfo = x.Job
        }).ToList();

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<TMDbLib.Objects.TvShows.Cast> media)
        => media.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = Img(ImageType.Profile, x.ProfilePath),
            ExtraInfo = x.Character
        });

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<ImageData> result)
        => result.Select(x => new WatchableVisualMedia
        {
            MediaType = MediaType.People,
            Image = Img(ImageType.Profile, x.FilePath)
        });

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<TvSeasonEpisode> media,
        int seriesId, string seriesName, TvSeason season = null)
        => media.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Episode,
            Name = $"Episode {x.EpisodeNumber}",
            EpisodeNumber = (int)x.EpisodeNumber,
            SeasonNumber = x.SeasonNumber,
            Image = Img(ImageType.Backdrop, x.StillPath),
            SeriesId = seriesId,
            SeriesName = seriesName,
            ExtraInfo = x.Name
        });

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<SearchTvSeason> media,
        int tvId, string seriesBackdrop)
        => media.Select(x => new WatchableVisualMedia
        {
            Id = tvId,
            Name = x.Name,
            MediaType = MediaType.Season,
            Image = Img(ImageType.Poster, x.PosterPath),
            SeasonNumber = x.SeasonNumber,
            Backdrop = seriesBackdrop
        });

    public static List<WatchableVisualMedia> ToMediaList(this WatchProviders? watchProviders)
    {
        var wp = watchProviders;
        wp.FlatRate ??= [];
        wp.Ads ??= [];
        wp.Buy ??= [];
        wp.Rent ??= [];
        wp.Free ??= [];

        return wp.FlatRate
            .Concat(wp.Free)
            .Concat(wp.Buy)
            .Concat(wp.Rent)
            .Concat(wp.Ads)
            .Select(x => new WatchableVisualMedia
            {
                Name = x.ProviderName,
                Image = Img(ImageType.Profile, x.LogoPath)
            }).ToList();
    }

    public static WatchableVisualMedia ToMedia(this TvSeasonEpisode episode)
        => new()
        {
            Id = episode.Id,
            MediaType = MediaType.Episode,
            Name = $"Episode {episode.EpisodeNumber}",
            Image = Img(ImageType.Backdrop, episode.StillPath),
            Backdrop = Img(ImageType.Backdrop, episode.StillPath),
            ExtraInfo = episode.Name
        };

    // ── HTTP ───────────────────────────────────────────────────────────────────

    public static async Task<SearchContainer<TMovie>> GetMoviesByUrl(this TMDbClient tmdbClient,
        HttpClient client, string url, int page)
    {
        url += $"page={page}&with_original_language={App.ServiceProvider.GetRequiredService<ISettingsService>().LangCode}";
        var response = await client.GetStringAsync(url);
        return JsonConvert.DeserializeObject<SearchContainer<TMovie>>(response);
    }
}