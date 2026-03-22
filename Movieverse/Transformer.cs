using Movieverse.Models;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.People;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.TvShows;
using Video = TMDbLib.Objects.General.Video;
using TSMovie = TMDbLib.Objects.Search.SearchMovie;
using Movie = TMDbLib.Objects.Movies.Movie;

namespace Movieverse;

public class Transformer
{
    public static Transformer Instance { get; } = new();

    //public List<WatchableVisualMedia> ToMediaList(List<TSMovie> media, bool showDescription = false)
    //{
    //    return media.Select(x => new WatchableVisualMedia
    //    {
    //        Id = x.Id,
    //        MediaType = MediaType.Movie,
    //        Name = x.Title ?? x.OriginalTitle,
    //        Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster), x.PosterPath),
    //        Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop), x.BackdropPath),
    //        TmdbRating = x.VoteAverage != 0 ? x.VoteAverage.ToString("0.0") : "",
    //        ExtraInfo = showDescription
    //            ? x.ReleaseDate.HasValue ? x.ReleaseDate.Value.Year.ToString() : ""
    //            : "",
    //        ContainsTrailer = x.Video
    //    }).ToList();
    //}

    public List<WatchableVisualMedia> ToMediaList(List<SearchBase> media, bool showDescription = false)
    {
        return media.Where(x => x.MediaType != TMDbLib.Objects.General.MediaType.Person).Select(x => new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = x.MediaType == TMDbLib.Objects.General.MediaType.Movie ? MediaType.Movie : MediaType.Tv,
            Name = GetMediaName(x),
            Image = GetImageSource(x, ImageType.Poster),
            Backdrop = GetImageSource(x, ImageType.Backdrop),
            TmdbRating = GetTmdbRating(x),
            ExtraInfo = GetExtraInfo(x)
        }).ToList();
    }
    public string GetMediaName(SearchBase x)
    {
        return x switch
        {
            SearchMovie movie => movie.Title ?? movie.OriginalTitle,
            SearchTv tv => tv.Name,
            _ => ""
        };
    }
    public string GetImageSource(SearchBase x, ImageType imageType)
    {
        return x switch
        {
            SearchMovie movie => imageType == ImageType.Poster ? AppConstants.GetImageSource(AppConstants.GetImagePrefix(imageType.ToString()), movie.PosterPath) :
                AppConstants.GetImageSource(AppConstants.GetImagePrefix(imageType.ToString()), movie.BackdropPath),
            SearchTv tv => imageType == ImageType.Poster ? AppConstants.GetImageSource(AppConstants.GetImagePrefix(imageType.ToString()), tv.PosterPath) :
                AppConstants.GetImageSource(AppConstants.GetImagePrefix(imageType.ToString()), tv.BackdropPath),
            _ => ""
        };
    }

    string GetTmdbRating(SearchBase x)
    {
        return x switch
        {
            SearchMovie m4 => m4.VoteAverage != 0 ? m4.VoteAverage.ToString("0.0") : "",
            SearchTv tv => tv.VoteAverage != 0 ? tv.VoteAverage.ToString("0.0") : "",
            _ => ""
        };
    }

    string GetExtraInfo(SearchBase x, bool showDescription = false)
    {
        if (!showDescription) return "";
        return x switch
        {
            SearchMovie m4 => m4.ReleaseDate.HasValue ? m4.ReleaseDate.Value.Year.ToString() : "",
            SearchTv tv => tv.FirstAirDate.HasValue ? tv.FirstAirDate.Value.Year.ToString() : "",
            _ => ""
        };
    }

    public List<WatchableVisualMedia> ToMediaList(List<Video> media, bool showDescription = false)
    {
        var data = media
            .Where(m => m.Site.Equals("YouTube", StringComparison.OrdinalIgnoreCase)
                        && (m.Type.Equals("Teaser", StringComparison.OrdinalIgnoreCase) ||
                            m.Type.Equals("Trailer", StringComparison.OrdinalIgnoreCase)))
            .Select(x => new WatchableVisualMedia
            { ExtraInfo = x.Name, Name = x.Key, MediaType = MediaType.Video, Image = $"https://i.ytimg.com/vi/{x.Key}/mqdefault.jpg" })
            .ToList();
        return data;
    }

    public List<WatchableVisualMedia> ToMediaList(IEnumerable<PersonResult> media)
    {
        return media.Select(x => new WatchableVisualMedia
        {
            Id = x.id,
            MediaType = MediaType.People,
            Name = x.name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.profile_path),
            TmdbRating = ""
        }).ToList();
    }

    public List<WatchableVisualMedia> ToMediaList(IEnumerable<SeriesResult> media)
    {
        return media.Select(x => new WatchableVisualMedia
        {
            Id = x.id,
            MediaType = MediaType.Tv,
            Name = x.name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.poster_path),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.backdrop_path),
            TmdbRating = x.vote_average != 0 ? x.vote_average.ToString("0.0") : ""
        }).ToList();
    }

    public SeriesDetailPageMedia ToMedia(SeriesDetailResult x)
    {
        var media = new SeriesDetailPageMedia
        {
            Id = x.id,
            MediaType = MediaType.Tv,
            Overview = x.overview,
            OriginalLanguage = AppConstants.LanguageMap1.TryGetValue(x.original_language, out var lang)
                ? lang
                : x.original_language,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.poster_path),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.backdrop_path),
            Name = x.name ?? x.name ?? x.original_name ?? x.original_name,
            Genres = x.genres,
            Tagline = x.tagline,
            Seasons = x.seasons,
            LastEpisodeToAir = x.last_episode_to_air
        };
        return media;
    }

    public WatchableVisualMedia ToWatchableVisualMedia(Movie x)
    {
        return new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Movie,
            Name = x.Title,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.PosterPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.BackdropPath),
            TmdbRating = x.VoteAverage != 0 ? x.VoteAverage.ToString("0.0") : ""
            //ContainsTrailer = x.Trailers?.Count() > 0,
        };
    }

    public WatchableVisualMedia ToWatchableVisualMedia(TvShow x)
    {
        return new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.Tv,
            Name = x.Name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Poster.ToString()), x.PosterPath),
            Backdrop = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Backdrop.ToString()), x.BackdropPath),
            TmdbRating = x.VoteAverage != 0 ? x.VoteAverage.ToString("0.0") : ""
            //ContainsTrailer = x.Trailers?.Count() > 0,
        };
    }

    public WatchableVisualMedia ToWatchableVisualMedia(Person x)
    {
        return new WatchableVisualMedia
        {
            Id = x.Id,
            MediaType = MediaType.People,
            Name = x.Name,
            Image = AppConstants.GetImageSource(AppConstants.GetImagePrefix(ImageType.Profile.ToString()), x.ProfilePath)
            //ContainsTrailer = x.Trailers?.Count() > 0,
        };
    }
}