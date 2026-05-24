using CommunityToolkit.Maui.Views;
using CommunityToolkit.Mvvm.Messaging;
using Movieverse.Messages;
using RadioButton = Microsoft.Maui.Controls.RadioButton;

namespace Movieverse.Pages;

public partial class LanguagePopup : Popup
{
    private readonly ISettingsService _settingsService;
    private RadioButton _prevRadioButton;

    public LanguagePopup(SettingsPageModel viewModel, ISettingsService settingsService)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _settingsService = settingsService;
    }

    private async void Section_Tapped(object sender, TappedEventArgs e)
    {
        if (_prevRadioButton != null)
            _prevRadioButton.IsChecked = false;

        var rb = sender as RadioButton;
        if (rb != null)
        {
            rb.IsChecked = true;
            var lang = rb.Content.ToString();
            await _settingsService.Initialization;
            _settingsService.Language = lang;
            _settingsService.LastDataChangedTime = DateTime.Now;
            WeakReferenceMessenger.Default.Send(new ChangeLanguageMessage(lang));
            await CloseAsync();
        }

        _prevRadioButton = rb;
    }
}
