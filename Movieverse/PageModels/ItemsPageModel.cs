using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Helpers;
using Movieverse.Models;
using System.Diagnostics;
using System.Globalization;

namespace Movieverse.PageModels;

[QueryProperty("Items", nameof(Items))]
[QueryProperty("ItemsTitle", nameof(ItemsTitle))]
[QueryProperty(nameof(CustomListId), nameof(CustomListId))]
public partial class ItemsPageModel : BasePageModel
{
    [ObservableProperty] private ObservableRangeCollection<WatchableVisualMedia> _items = new();
    [ObservableProperty] private string _itemsTitle = "All items";
    [ObservableProperty] private string _customListId;

    public bool CanAddSimilarTitles => !string.IsNullOrWhiteSpace(CustomListId);

    public ItemsPageModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient,
        StorageService storageService, ISettingsService settingsService) : base(
        tmdbService, connectivity, oClient, storageService, settingsService)
    {
    }

    partial void OnCustomListIdChanged(string value) =>
        OnPropertyChanged(nameof(CanAddSimilarTitles));

    public ObservableRangeCollection<WatchableVisualMedia> DataCollection { get; set; } = new();

    protected override async Task LoadData(bool isForceRefresh = false)
    {
        DataCollection.AddRange(Items);
    }

    [RelayCommand]
    private async Task SortItems()
    {
        if (Items == null || Items.Count < 2)
            return;

        const string titleAscending = "Title (A-Z)";
        const string titleDescending = "Title (Z-A)";
        const string ratingDescending = "Rating (high to low)";
        const string ratingAscending = "Rating (low to high)";
        var selected = await Shell.Current.DisplayActionSheetAsync(
            "Sort titles",
            "Cancel",
            null,
            titleAscending,
            titleDescending,
            ratingDescending,
            ratingAscending);

        IEnumerable<WatchableVisualMedia> sorted = selected switch
        {
            titleAscending => Items.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase),
            titleDescending => Items.OrderByDescending(item => item.Name, StringComparer.CurrentCultureIgnoreCase),
            ratingDescending => Items.OrderByDescending(GetRating),
            ratingAscending => Items.OrderBy(GetRating),
            _ => null
        };

        if (sorted != null)
            Items.ReplaceRange(sorted);
    }

    [RelayCommand]
    private async Task AddSimilarTitles()
    {
        if (!CanAddSimilarTitles || Items == null || IsBusy)
            return;

        IsBusy = true;
        try
        {
            var sourceItems = Items
                .Where(item => item.MediaType is MediaType.Movie or MediaType.Tv)
                .Take(3)
                .ToList();
            if (sourceItems.Count == 0)
            {
                await Shell.Current.DisplayAlertAsync(
                    "No similar titles",
                    "Add a movie or TV show to this list first.",
                    "OK");
                return;
            }

            var similarityTasks = sourceItems.Select(async item =>
            {
                if (item.MediaType == MediaType.Tv)
                {
                    var show = await _tmdbService.GetTvShow(item.Id);
                    return show?.Similar?.Results?.ToMediaList() ?? new List<WatchableVisualMedia>();
                }

                var movie = await _tmdbService.GetMovieAsync(item.Id);
                return movie?.Similar?.Results?.ToMediaList() ?? new List<WatchableVisualMedia>();
            });

            var existing = Items
                .Select(item => $"{item.MediaType}:{item.Id}")
                .ToHashSet(StringComparer.Ordinal);
            var suggestions = (await Task.WhenAll(similarityTasks))
                .SelectMany(items => items)
                .Where(item => !existing.Contains($"{item.MediaType}:{item.Id}"))
                .DistinctBy(item => $"{item.MediaType}:{item.Id}")
                .Take(5)
                .ToList();

            if (suggestions.Count == 0)
            {
                await Shell.Current.DisplayAlertAsync(
                    "No similar titles",
                    "There are no new similar titles to add right now.",
                    "OK");
                return;
            }

            var titles = string.Join("\n", suggestions.Select(item => $"• {item.Name}"));
            var confirmed = await Shell.Current.DisplayAlertAsync(
                "Add similar titles",
                $"Add these titles to “{ItemsTitle}”?\n\n{titles}",
                "Add titles",
                "Cancel");
            if (!confirmed)
                return;

            foreach (var suggestion in suggestions)
            {
                await _storageService.AddToCustomMediaList(CustomListId, suggestion);
                Items.Add(suggestion);
            }

            _settingsService.LastDataChangedTime = DateTime.Now;
            await CommunityToolkit.Maui.Alerts.Toast
                .Make($"Added {suggestions.Count} similar titles")
                .Show();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Could not add similar titles to custom list: {ex.Message}");
            SentryHelper.Send(() => Sentry.SentrySdk.CaptureException(ex));
            await Shell.Current.DisplayAlertAsync(
                "Could not add titles",
                "The list could not be updated. Please try again.",
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static double GetRating(WatchableVisualMedia item) =>
        double.TryParse(item.TmdbRating, NumberStyles.Float, CultureInfo.InvariantCulture, out var rating)
            ? rating
            : 0;

    //[RelayCommand]
    //private Task Apearing()
    //{
    //    if (!_dataLoaded)
    //    {
    //        DataCollection.AddRange(Items);
    //        _dataLoaded = true;
    //    }

    //    return Task.CompletedTask;
    //}
}