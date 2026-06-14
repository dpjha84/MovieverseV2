#if ANDROID
using AndroidX.Lifecycle;
using Plugin.Firebase.Auth.Google;
using Plugin.Firebase.Auth.Platforms.Android;
#endif

namespace Movieverse.Pages
{
    public partial class MainPage : EdgeToEdgePage
    {
        private readonly IAuthService googleService;
        MoviesViewModel _viewModel;

        public MainPage(MoviesViewModel model, IAuthService googleService)
        {
            InitializeComponent();
            BindingContext = _viewModel =model;
            this.googleService = googleService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            _ = TryShowHintsAsync();
        }

        private async Task TryShowHintsAsync()
        {
            // Wait for data to be loaded — poll every 500ms up to 10 seconds
            var timeout = DateTime.Now.AddSeconds(10);
            while (_viewModel.TrendingMovies.Count == 0)
            {
                if (DateTime.Now > timeout) return; // give up
                await Task.Delay(500);
            }

            await ShowHintsIfNeeded();
        }

        private async void OnHintTapped(object sender, TappedEventArgs e)
        {
            await SwipeHint.DismissAsync();
        }

        private async Task ShowHintsIfNeeded()
        {
            if(!googleService.UserLoggedIn) return;

            if (_viewModel.TrendingMovies.Count == 0) return;

            if (!Preferences.Get("hint_trending_swipe", false))
            {
                await Task.Delay(1500);
                SwipeHint.HintType = "swipe";
                SwipeHint.HintText = "Swipe to explore trending movies and shows";
                await SwipeHint.ShowAsync();
                Preferences.Set("hint_trending_swipe", true);

                // ✅ Show scroll hint immediately after swipe hint finishes
                await Task.Delay(2000);
                SwipeHint.HintType = "scroll";
                SwipeHint.HintText = "Scroll down for more movies and shows";
                await SwipeHint.ShowAsync();
                Preferences.Set("hint_main_scroll", true);
            }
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