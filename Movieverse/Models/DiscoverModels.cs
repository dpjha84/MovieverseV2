using CommunityToolkit.Mvvm.ComponentModel;

namespace Movieverse.Models;

/// <summary>Represents a TMDB genre with selection state for the filter chip UI.</summary>
public partial class GenreItem : ObservableObject
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    [ObservableProperty] private bool _isSelected;
}

/// <summary>A sort option with display name and selection state.</summary>
public partial class SortOption : ObservableObject
{
    /// <summary>TMDB sort_by parameter value, e.g. "popularity.desc".</summary>
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    [ObservableProperty] private bool _isSelected;
}

/// <summary>Language filter option shown in the Picker.</summary>
public class LanguageOption
{
    /// <summary>ISO 639-1 code, or "all" for no filter.</summary>
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}
