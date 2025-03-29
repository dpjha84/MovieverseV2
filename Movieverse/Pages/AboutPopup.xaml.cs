namespace Movieverse.Pages;

public partial class AboutPopup
{
    public AboutPopup(SettingsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}