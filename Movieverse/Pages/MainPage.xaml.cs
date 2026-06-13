#if ANDROID
using Plugin.Firebase.Auth.Google;
using Plugin.Firebase.Auth.Platforms.Android;
#endif

namespace Movieverse.Pages
{
    public partial class MainPage : EdgeToEdgePage
    {
        private readonly IAuthService googleService;

        public MainPage(MoviesViewModel model, IAuthService googleService)
        {
            InitializeComponent();
            BindingContext = model;
            this.googleService = googleService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Show swipe hint only on very first launch
            //if (!Preferences.Get("swipe_hint_shown", false))
            //{
                await Task.Delay(1500); // Wait for content to load first
                await SwipeHint.ShowAsync();
                //Preferences.Set("swipe_hint_shown", true);
            //}
        }

        private async void OnHintTapped(object sender, TappedEventArgs e)
        {
            await SwipeHint.DismissAsync();
        }

        protected override bool OnBackButtonPressed()
        {
            // Fire and forget the async dialog
            Dispatcher.Dispatch(async () =>
            {
                bool answer = await DisplayAlertAsync("Exit Movieverse?", "Do you want to exit?", "Yes", "No");
                if (answer)
                {
                    Application.Current?.Quit();
                }
            });

            // Return true to prevent the OS from closing the app immediately
            return true;
        }
    }

    public class BasePage : ContentPage
    {
        protected override void OnNavigatedTo(NavigatedToEventArgs args)
        {
            try
            {
                base.OnNavigatedTo(args);
            }
            catch (ObjectDisposedException)
            {
                // Suppress MAUI Shell DI scope disposal race condition
            }
        }
    }
}