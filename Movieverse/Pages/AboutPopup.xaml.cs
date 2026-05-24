using CommunityToolkit.Maui.Views;

namespace Movieverse.Pages;

public partial class AboutPopup : Popup
{
    public AboutPopup(SettingsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
