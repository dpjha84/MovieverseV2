using Movieverse.Models;

namespace Movieverse.Selectors;

public class MovieListDataTemplateSelector : DataTemplateSelector
{
    public DataTemplate MovieListTemplate { get; set; }
    public DataTemplate PeopleListTemplate { get; set; }
    public DataTemplate TrendingMoviesTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        if (item is not MediaList list)
            return MovieListTemplate;

        if (list.Title.Contains("People", StringComparison.InvariantCultureIgnoreCase)
            || list.Title.Contains("Cast", StringComparison.InvariantCultureIgnoreCase)
            || list.Tag == "People")
            return PeopleListTemplate;

        return list.Title.Contains("trending", StringComparison.InvariantCultureIgnoreCase)
            ? TrendingMoviesTemplate
            : MovieListTemplate;
    }
}

public class MovieListDataTemplateSelector1 : DataTemplateSelector
{
    public DataTemplate MovieListTemplate { get; set; }
    public DataTemplate EpisodeTemplate { get; set; }
    public DataTemplate VideoTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        var media = item as WatchableVisualMedia;
        return media.MediaType switch
        {
            MediaType.Episode => EpisodeTemplate,
            MediaType.Video => VideoTemplate,
            _ => MovieListTemplate
        };
    }
}

public class DefaultDataTemplateSelector : DataTemplateSelector
{
    public DataTemplate MovieListTemplate { get; set; }
    public DataTemplate PeopleListTemplate { get; set; }
    public DataTemplate PeopleFullScreenListTemplate { get; set; }
    public DataTemplate TrendingMoviesTemplate { get; set; }
    public DataTemplate VideoTemplate { get; set; }
    public DataTemplate DiscoverTemplate { get; set; }
    public DataTemplate SeasonEpisodeTemplate { get; set; }
    public DataTemplate SeasonTemplate { get; set; }
    public DataTemplate ReviewsTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        if (item is not MediaList list)
            return MovieListTemplate;

        if (list.Title.Contains("video", StringComparison.InvariantCultureIgnoreCase)
            || list.Title.Contains("trailer", StringComparison.InvariantCultureIgnoreCase))
            return VideoTemplate;
        if (list.Title.Contains("episode", StringComparison.InvariantCultureIgnoreCase))
            return SeasonEpisodeTemplate;

        if (list.Title.Contains("review", StringComparison.InvariantCultureIgnoreCase))
            return ReviewsTemplate;

        if (list.Title.Contains("discover", StringComparison.InvariantCultureIgnoreCase))
            return DiscoverTemplate;

        //if (list.Title.Contains("season", StringComparison.InvariantCultureIgnoreCase))
        // return SeasonTemplate;

        if (list.Title.Contains("Full Screen Images", StringComparison.InvariantCultureIgnoreCase))
            return PeopleFullScreenListTemplate;

        if (list.Title.Contains("People", StringComparison.InvariantCultureIgnoreCase)
            || list.Title.Contains("Cast", StringComparison.InvariantCultureIgnoreCase)
            || list.Tag == "People"
            || list.Title.Contains("stars", StringComparison.InvariantCultureIgnoreCase)
            || list.Title.Contains("crew", StringComparison.InvariantCultureIgnoreCase))
            return PeopleListTemplate;

        return list.Title.Contains("trending", StringComparison.InvariantCultureIgnoreCase)
            ? TrendingMoviesTemplate
            : MovieListTemplate;
    }
}