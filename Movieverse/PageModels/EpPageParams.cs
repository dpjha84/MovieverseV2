using TMDbLib.Objects.Search;

namespace Movieverse.PageModels;

public class EpPageParams
{
    public int SeasonNumber { get; set; }
    public string SeasonPosterPath { get; set; }
    public int SeriesId { get; set; }
    public string SeriesName { get; set; }
    public TvSeasonEpisode Episode { get; set; }
}
