using AsyncAwaitBestPractices;

namespace Movieverse.Pages;

public partial class ProfilePage
{
    private readonly IGoogleAuthService googleService;
    public ProfilePage(ProfilePageModel model, IGoogleAuthService googleService)
    {
        InitializeComponent();
        BindingContext = model;
        this.googleService = googleService;
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
    }

    protected override bool OnBackButtonPressed()
    {
        ((AppShell)App.Current.MainPage).SwitchtoTab(0);
        //MainThread.BeginInvokeOnMainThread(async () =>
        //	await GoToMainPageAsync());
        //GoToMainPageAsync().ConfigureAwait(false).GetAwaiter().GetResult();
        return true;
    }

    //private async void Button_Clicked(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        var user = await googleService.LoginWithGoogleAsync();
    //        if (user != null)
    //        {
    //            lblUser.Text = user.DisplayName;
    //            loginText.IsVisible = false;
    //            imgUser.Source = user.PhotoUrl;
    //            btnSignIn.IsVisible = false;
    //            //((AppShell)App.Current.MainPage).SwitchtoTab(1);
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        await App.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
    //    }
    //}

    //private async Task GoToMainPageAsync()
    //{
    //	await Shell.Current.Navigation.PopToRootAsync(true);
    //	await Shell.Current.GoToAsync(nameof(MainPage), true);
    //	((AppShell)App.Current.MainPage).SwitchtoTab(0);
    //}
}