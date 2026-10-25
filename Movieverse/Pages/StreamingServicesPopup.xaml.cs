using CommunityToolkit.Maui.Views;

namespace Movieverse.Pages;

public partial class StreamingServicesPopup : Popup
{
    private readonly SettingsPageModel _viewModel;

    public StreamingServicesPopup(SettingsPageModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    private async void Apply_OnClicked(object sender, EventArgs e)
    {
        await _viewModel.SaveStreamingServiceSelectionAsync();
        await CloseAsync();
    }
}
