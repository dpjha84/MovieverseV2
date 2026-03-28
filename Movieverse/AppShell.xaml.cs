using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using Font = Microsoft.Maui.Font;

namespace Movieverse
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            //Routing.RegisterRoute("MovieDetails", typeof(DetailsPage));
            // REGISTER ROUTES: Essential for GoToAsync to work
            ////Routing.RegisterRoute(nameof(Pages.DetailsPage), typeof(Pages.DetailsPage));
            ////Routing.RegisterRoute(nameof(Pages.CastDetailsPage), typeof(Pages.CastDetailsPage));
            //Routing.RegisterRoute(nameof(Pages.SeriesDetailsPage), typeof(Pages.SeriesDetailsPage));
            //Routing.RegisterRoute(nameof(Pages.SearchPage), typeof(Pages.SearchPage));
            //Routing.RegisterRoute(nameof(Pages.DisclaimerPage), typeof(Pages.DisclaimerPage));
            //Routing.RegisterRoute(nameof(Pages.CustomizePreferencesPage), typeof(Pages.CustomizePreferencesPage));
        }
        public static async Task DisplaySnackbarAsync(string message)
        {
            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

            var snackbarOptions = new SnackbarOptions
            {
                BackgroundColor = Color.FromArgb("#FF3300"),
                TextColor = Colors.White,
                ActionButtonTextColor = Colors.Yellow,
                CornerRadius = new CornerRadius(0),
                Font = Font.SystemFontOfSize(18),
                ActionButtonFont = Font.SystemFontOfSize(14)
            };

            var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);

            await snackbar.Show(cancellationTokenSource.Token);
        }

        public static async Task DisplayToastAsync(string message)
        {
            // Toast is currently not working in MCT on Windows
            if (OperatingSystem.IsWindows())
                return;

            var toast = Toast.Make(message, textSize: 18);

            var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await toast.Show(cts.Token);
        }

        public void SwitchtoTab(int tabIndex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                switch (tabIndex)
                {
                    case 0: shelltabbar.CurrentItem = shelltab_0; break;
                    case 1: shelltabbar.CurrentItem = shelltab_1; break;
                        //case 2: shelltabbar.CurrentItem = shelltab_2; break;
                        //case 3: shelltabbar.CurrentItem = shelltab_3; break;
                }
                ;
            });
        }

        //private void SfSegmentedControl_SelectionChanged(object sender, Syncfusion.Maui.Toolkit.SegmentedControl.SelectionChangedEventArgs e)
        //{
        //    Application.Current!.UserAppTheme = e.NewIndex == 0 ? AppTheme.Light : AppTheme.Dark;
        //}
    }
}
