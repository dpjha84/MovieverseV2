using CommunityToolkit.Mvvm.Messaging;
using Mopups.Services;
using RadioButton = Microsoft.Maui.Controls.RadioButton;

namespace Movieverse.Pages;

public partial class ImageQualityPopup
{
    private RadioButton _prevRadioButton;

    public ImageQualityPopup(SettingsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void Section_Tapped(object sender, TappedEventArgs e)
    {
        if (_prevRadioButton != null) _prevRadioButton.IsChecked = false;
        var rb = sender as RadioButton;
        if (rb != null)
        {
            rb.IsChecked = true;
            var quality = rb.Content.ToString();
            Globals.ImageQuality = quality;
            WeakReferenceMessenger.Default.Send(new ImageQualityChangedMessage(quality));
            await MopupService.Instance.PopAsync();
        }

        _prevRadioButton = rb;
    }
}