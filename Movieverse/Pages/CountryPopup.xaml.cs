using CommunityToolkit.Mvvm.Messaging;
using Mopups.Services;
using Movieverse.PageModels;
using RadioButton = Microsoft.Maui.Controls.RadioButton;

namespace Movieverse.Pages;

public partial class LanguagePopup
{
    private RadioButton _prevRadioButton;
    ISettingsService _settingsService;

    public LanguagePopup(SettingsPageModel viewModel, ISettingsService settingsService)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _settingsService = settingsService;
    }

    private async void Section_Tapped(object sender, TappedEventArgs e)
    {
        if (_prevRadioButton != null) _prevRadioButton.IsChecked = false;

        var rb = sender as RadioButton;
        if (rb != null)
        {
            rb.IsChecked = true;
            var lang = rb.Content.ToString();
            var SettingsService = App.ServiceProvider.GetRequiredService<ISettingsService>();
            await SettingsService?.Initialization;
            _settingsService.Language = lang;
            _settingsService.LastDataChangedTime = DateTime.Now;
            //App.ServiceProvider.GetRequiredService<TmdbService>()?.ResetInitialization();
            WeakReferenceMessenger.Default.Send(new ChangeLanguageMessage(lang));
            await MopupService.Instance.PopAsync();
        }

        _prevRadioButton = rb;
    }
}

public partial class CountryPopup
{
    private RadioButton _prevRadioButton;
    ISettingsService _settingsService;

    public CountryPopup(SettingsPageModel viewModel, ISettingsService settingsService)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _settingsService = settingsService;
    }

    private async void Section_Tapped(object sender, TappedEventArgs e)
    {
        if (_prevRadioButton != null) _prevRadioButton.IsChecked = false;
        var rb = sender as RadioButton;
        if (rb != null)
        {
            rb.IsChecked = true;
            var region = rb.Content.ToString();
            var SettingsService = App.ServiceProvider.GetRequiredService<ISettingsService>();
            await SettingsService?.Initialization;
            _settingsService.Region = region;
            _settingsService.LastDataChangedTime = DateTime.Now;
            //App.ServiceProvider.GetRequiredService<TmdbService>()?.ResetInitialization();
            WeakReferenceMessenger.Default.Send(new ChangeRegionMessage(region));
            await MopupService.Instance.PopAsync();
        }

        _prevRadioButton = rb;
    }
}