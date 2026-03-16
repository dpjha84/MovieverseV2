using Mopups.PreBaked.PopupPages.Login;

namespace Movieverse.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}