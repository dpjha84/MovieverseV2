#if ANDROID
using Plugin.Firebase.Auth.Google;
using Plugin.Firebase.Auth.Platforms.Android;
#endif

namespace Movieverse.Pages
{
    public partial class MainPage : ContentPage
    {
        private readonly IGoogleAuthService googleService;

        public MainPage(MoviesViewModel model, IGoogleAuthService googleService)
        {
            InitializeComponent();
            BindingContext = model;
            this.googleService = googleService;
        }

        protected override bool OnBackButtonPressed()
        {
            Task<bool> answer = DisplayAlert("Exit Movieverse?", "Do you want to exit?", "Yes", "No");
            answer.ContinueWith(task =>
            {
                if (task.Result)
                {
                    Application.Current.Quit();
                }
            });
            return true;
        }

        private async void Button_Clicked(object sender, EventArgs e)
        {
            try
            {
                var user = await googleService.LoginWithGoogleAsync();
                if (user != null)
                {
                    ((AppShell)App.Current.MainPage).SwitchtoTab(1);
                }
            }
            catch (Exception ex)
            {
                await App.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
            }
        }
    }


}