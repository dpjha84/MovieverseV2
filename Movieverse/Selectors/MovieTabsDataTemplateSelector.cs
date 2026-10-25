using Movieverse.Models;

namespace Movieverse.Selectors;

/// <summary>
/// Optimized selector for individual media items (WatchableVisualMedia)
/// </summary>
public class MovieListDataTemplateSelector : DataTemplateSelector
{
    public DataTemplate MovieListTemplate { get; set; }
    public DataTemplate EpisodeTemplate { get; set; }
    public DataTemplate VideoTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        if (item is not WatchableVisualMedia media)
            return MovieListTemplate;

        return media.MediaType switch
        {
            MediaType.Episode => EpisodeTemplate ?? MovieListTemplate,
            MediaType.Video => VideoTemplate ?? MovieListTemplate,
            _ => MovieListTemplate
        };
    }
}

/// <summary>
/// High-performance selector for main page rows (MediaList)
/// </summary>
public class DefaultDataTemplateSelector : DataTemplateSelector
{
    // Property grouped for better readability in XAML
    public DataTemplate MovieListTemplate { get; set; }
    public DataTemplate PeopleListTemplate { get; set; }
    public DataTemplate PeopleFullScreenListTemplate { get; set; }
    public DataTemplate TrendingMoviesTemplate { get; set; }
    public DataTemplate RecommendationsTemplate { get; set; }
    public DataTemplate TopRatedListTemplate { get; set; }
    public DataTemplate VideoTemplate { get; set; }
    public DataTemplate DiscoverTemplate { get; set; }
    public DataTemplate SeasonEpisodeTemplate { get; set; }
    public DataTemplate ReviewsTemplate { get; set; }
    //public DataTemplate WatchNowTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        if (item is not MediaList list)
            return MovieListTemplate;

        // HIGH PERFORMANCE: Logic moved to the Model's 'ListType' property
        // This avoids expensive string.Contains() checks during scrolling.
        return list.ListType switch
        {
            MediaListType.Video => VideoTemplate,
            MediaListType.Episode => SeasonEpisodeTemplate,
            MediaListType.Review => ReviewsTemplate,
            MediaListType.Discover => DiscoverTemplate,
            MediaListType.FullScreen => PeopleFullScreenListTemplate,
            MediaListType.People => PeopleListTemplate,
            MediaListType.Trending => TrendingMoviesTemplate,
            MediaListType.Recommendations => RecommendationsTemplate,
            MediaListType.TopRated => TopRatedListTemplate,
            _ => MovieListTemplate
        } ?? MovieListTemplate; // Fallback if specific template is missing
    }
}
