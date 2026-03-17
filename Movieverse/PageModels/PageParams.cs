using Movieverse.Models;
using TMDbLib.Objects.Search;
using TMDbLib.Objects.TvShows;

namespace Movieverse.PageModels;

public class PageParams
{
    public TvSeason Season { get; set; }
    public WatchableVisualMedia Series { get; set; }
    public TvSeasonEpisode Episode { get; set; }
    public int SeriesId { get; set; }
    public string SeriesName { get; set; }
    public string SeriesBackdrop { get; set; }
}
