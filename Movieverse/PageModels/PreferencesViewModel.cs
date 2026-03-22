using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Country = Movieverse.Pages.Country;
using Language = Movieverse.Pages.Language;
//using TraktNet;

namespace Movieverse.PageModels;

public partial class PreferencesViewModel : SettingsPageModel
{
    public PreferencesViewModel(StorageService storageService, TmdbService tmdbService, IInAppReviewService reviewService) : base(storageService, tmdbService, null, reviewService)
    {

    }

    [RelayCommand]
    private Task RefreshAsync()
    {
        Settings.Clear();
        Countries.Clear();
        Languages.Clear();
        ImageQualities.Clear();

        Settings.Add(new SettingsItem { Name = "Movie Language Preference", Value = Globals.Language });
        Settings.Add(new SettingsItem { Name = "Region", Value = Globals.Region });
        Settings.Add(new SettingsItem { Name = "Image Quality", Value = Globals.ImageQuality });

        foreach (var language in Globals.LanguageMap.Keys.OrderBy(x => x))
            Languages.Add(new Language
            {
                Name = language,
                Selected = Globals.Language == language
            });
        foreach (var region in Globals.CountryMap.Keys.OrderBy(x => x))
            Countries.Add(new Country
            {
                Name = region,
                Selected = Globals.Region == region
            });

        var qualities = new[] { "High", "Medium", "Low" };
        foreach (var q in qualities)
            ImageQualities.Add(new ImageQuality
            {
                Name = q,
                Selected = Globals.ImageQuality == q
            });

        WeakReferenceMessenger.Default.SafeRegister<ChangeLanguageMessage>(this, (_, m) => ChangeLanguage(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ChangeRegionMessage>(this, (_, m) => ChangeRegion(m.Value));
        WeakReferenceMessenger.Default.SafeRegister<ImageQualityChangedMessage>(this,
                        (_, m) => ChangeImageQuality(m.Value));

        return Task.CompletedTask;
    }
}
