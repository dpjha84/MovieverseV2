using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Caching;
using Movieverse.Messages;
using Movieverse.Models;

namespace Movieverse.PageModels;

public partial class PreferencesViewModel : SettingsPageModel
{
    private readonly ISettingsService _settingsService;

    public PreferencesViewModel(
        TmdbService tmdbService,
        IInAppReviewService reviewService,
        ISettingsService settingsService,
        IWeeklyRecapService weeklyRecapService)
        : base(tmdbService, null, reviewService, settingsService, weeklyRecapService)
    {
        _settingsService = settingsService;
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await _settingsService.Initialization;
        Settings.Clear();
        Countries.Clear();
        Languages.Clear();
        ImageQualities.Clear();

        Settings.Add(new SettingsItem { Name = "Movie Language Preference", Value = _settingsService.Language });
        Settings.Add(new SettingsItem { Name = "Region", Value = _settingsService.Region });
        Settings.Add(new SettingsItem { Name = "Image Quality", Value = _settingsService.ImageQuality });

        foreach (var language in AppConstants.LanguageMap.Keys.OrderBy(x => x))
            Languages.Add(new Language
            {
                Name = language,
                Selected = _settingsService.Language == language
            });
        foreach (var region in AppConstants.CountryMap.Keys.OrderBy(x => x))
            Countries.Add(new Country
            {
                Name = region,
                Selected = _settingsService.Region == region
            });

        var qualities = new[] { "High", "Medium", "Low" };
        foreach (var q in qualities)
            ImageQualities.Add(new ImageQuality
            {
                Name = q,
                Selected = _settingsService.ImageQuality == q
            });

        WeakReferenceMessenger.Default.SafeRegister<ChangeLanguageMessage>(this, (_, m) => ChangeLanguage(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ChangeRegionMessage>(this, (_, m) => ChangeRegion(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ImageQualityChangedMessage>(this,
                        (_, m) => ChangeImageQuality(m.Value));

        return;
    }
}
