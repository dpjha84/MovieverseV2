using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Caching;
using Country = Movieverse.Pages.Country;
using Language = Movieverse.Pages.Language;
//using TraktNet;

namespace Movieverse.PageModels;

public partial class PreferencesViewModel : SettingsPageModel
{
    public PreferencesViewModel(StorageService storageService, TmdbService tmdbService, IInAppReviewService reviewService, ILocalCache localCache, ISettingsService settingsService) : base(storageService, tmdbService, null, reviewService, localCache, settingsService)
    {

    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var SettingsService = App.ServiceProvider.GetRequiredService<ISettingsService>();
        await SettingsService?.Initialization;
        Settings.Clear();
        Countries.Clear();
        Languages.Clear();
        ImageQualities.Clear();

        Settings.Add(new SettingsItem { Name = "Movie Language Preference", Value = SettingsService.Language });
        Settings.Add(new SettingsItem { Name = "Region", Value = SettingsService.Region });
        Settings.Add(new SettingsItem { Name = "Image Quality", Value = SettingsService.ImageQuality });

        foreach (var language in AppConstants.LanguageMap.Keys.OrderBy(x => x))
            Languages.Add(new Language
            {
                Name = language,
                Selected = SettingsService.Language == language
            });
        foreach (var region in AppConstants.CountryMap.Keys.OrderBy(x => x))
            Countries.Add(new Country
            {
                Name = region,
                Selected = SettingsService.Region == region
            });

        var qualities = new[] { "High", "Medium", "Low" };
        foreach (var q in qualities)
            ImageQualities.Add(new ImageQuality
            {
                Name = q,
                Selected = SettingsService.ImageQuality == q
            });

        WeakReferenceMessenger.Default.SafeRegister<ChangeLanguageMessage>(this, (_, m) => ChangeLanguage(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ChangeRegionMessage>(this, (_, m) => ChangeRegion(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ImageQualityChangedMessage>(this,
                        (_, m) => ChangeImageQuality(m.Value));

        return;
    }
}
