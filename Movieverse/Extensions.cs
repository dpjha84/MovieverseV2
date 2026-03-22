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

    public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> source)
    {
        var enumerable = source.ToList();
        try
        {
            var list = enumerable;
            var n = list.Count;
            while (n > 1)
            {
                n--;
                var k = rng.Next(n + 1);
                (list[k], list[n]) = (list[n], list[k]);
            }

            return list;
        }
        catch (Exception)
        {
            Console.WriteLine("Error in Shuffle!");
        }

        return enumerable;
    }

    public static TaskAwaiter<T> GetAwaiter<T>(this Lazy<Task<T>> asyncTask)
    {
        return asyncTask.Value.GetAwaiter();
    }

    public static void SafeRegister<T>(this WeakReferenceMessenger messenger, object recipient,
        MessageHandler<object, T> handler)
        where T : class
    {
        if (WeakReferenceMessenger.Default.IsRegistered<T>(recipient))
            return;

        WeakReferenceMessenger.Default.Register<T>(recipient,
            (o, m) => { MainThread.BeginInvokeOnMainThread(() => { handler?.Invoke(o, m); }); });
    }

    public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<TMovie> container,
        bool showDescription = false)
    {
        return container.Results.ToMediaList(showDescription);
    }

    public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<SearchPerson> container)
    {
        return container.Results.ToMediaList();
    }

    public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<SearchTv> container,
        bool showDescription = false)
    {
        return container.Results.ToMediaList(showDescription);
    }

    public static List<WatchableVisualMedia> ToMediaList(this IEnumerable<SearchMovie> container,
        bool showDescription = false)
    {
        return container.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Movie,
            Name = x.Title ?? x.OriginalTitle,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.PosterPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.BackdropPath),
            TmdbRating = x.VoteAverage != 0 ? x.VoteAverage.ToString("0.0") : "",
            ExtraInfo = showDescription
                ? x.ReleaseDate.HasValue ? x.ReleaseDate.Value.ToString("dd-MMM-yyyy") : ""
                : ""
        }).ToList();
    }

    public static List<WatchableVisualMedia> ToMediaList(this IEnumerable<SearchPerson> input)
    {
        return input.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.ProfilePath),
            TmdbRating = ""
        }).ToList();
    }

    public static List<WatchableVisualMedia> ToMediaList(this IEnumerable<SearchTv> input, bool showDescription = false)
    {
        return input.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Tv,
            Name = x.Name,
            SeriesName = x.Name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.PosterPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.BackdropPath),
            TmdbRating = x.VoteAverage != 0 ? x.VoteAverage.ToString("0.0") : "",
            ExtraInfo = showDescription
                ? x.FirstAirDate.HasValue ? x.FirstAirDate.Value.Year.ToString("dd-MMM-yyyy") : ""
                : ""
        }).ToList();
    }

    //public static List<WatchableVisualMedia> ToMediaList(this SearchContainer<SearchBase> container)
    //{
    //	return container.Results.Select(x => new WatchableVisualMedia
    //	{
    //		Id = x.Id,
    //		//MediaType = x.MediaType,
    //		//Name = x.Name,
    //		//Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile), x.ProfilePath),
    //		//TmdbRating = ""
    //	}).ToList();
    //}

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<ImageData> result)
    {
        return result.Select(x => new WatchableVisualMedia
        {
            MediaType = MediaType.People,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.FilePath)
        });
    }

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
                Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.LogoPath)
            }).ToList();
    }

    public static List<WatchableVisualMedia> ToMediaList(this List<Cast> media)
    {
        return media.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = !string.IsNullOrWhiteSpace(x.ProfilePath) ? AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.ProfilePath) : "user",
            ExtraInfo = x.Character
        }).ToList();
    }

    public static List<WatchableVisualMedia> ToMediaList(this List<TMDbLib.Objects.General.Crew> media)
    {
        return media.OrderByDescending(x => x.Popularity).Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = !string.IsNullOrWhiteSpace(x.ProfilePath) ? AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.ProfilePath) : "user",
            ExtraInfo = x.Job
        }).ToList();
    }

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<TMDbLib.Objects.TvShows.Cast> media)
    {
        return media.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.ProfilePath),
            ExtraInfo = x.Character
        }).ToList();
    }

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<TvSeasonEpisode> media, int seriesId, string seriesName, TvSeason season = null)
    {
        return media.Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Episode,
            Name = $"Episode {x.EpisodeNumber}",
            EpisodeNumber = x.EpisodeNumber,
            SeasonNumber = x.SeasonNumber,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.StillPath),
            SeriesId = seriesId,
            SeriesName = seriesName,
            ExtraInfo = x.Name
        }).ToList();
    }

    public static WatchableVisualMedia ToMedia(this TvSeasonEpisode episode)
    {
        return new WatchableVisualMedia
        {
            Id = episode.Id,
            MediaType = MediaType.Episode,
            Name = $"Episode {episode.EpisodeNumber}",
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), episode.StillPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), episode.StillPath),
            ExtraInfo = episode.Name
        };
    }

    public static IEnumerable<WatchableVisualMedia> ToMediaList(this List<SearchTvSeason> media, int tvId, string seriesBackdrop)
    {
        var data = media.Select(x => new WatchableVisualMedia
        {
            Id = tvId,
            Name = x.Name,
            MediaType = MediaType.Season,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.PosterPath),
            SeasonNumber = x.SeasonNumber,
            Backdrop = seriesBackdrop
        }).ToList();
        return data;
    }

    public static async Task<SearchContainer<TMovie>> GetMoviesByUrl(this TMDbClient tmdbClient, HttpClient client,
        string url, int page)
    {
        url += $"page={page}&with_original_language={App.ServiceProvider.GetRequiredService<ISettingsService>().LangCode}";
        //var response = await client.GetFromJsonAsync<SearchContainer<TMovie>>(url);
        var response = await client.GetStringAsync(url);
        //return response ?? new SearchContainer<TMovie>();
        //if (response.IsSuccessStatusCode)
        //{
        //var data = await response.Content.ReadAsStringAsync();
        var respons1 = JsonConvert.DeserializeObject<SearchContainer<TMovie>>(response);
        return respons1;
        //}
    }
}