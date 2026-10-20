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
                    case 2: shelltabbar.CurrentItem = shelltab_2; break;
                    case 3: shelltabbar.CurrentItem = shelltab_3; break;
                    case 4: shelltabbar.CurrentItem = shelltab_4; break;
                }
                ;
            });
        }

        public void OpenWatchlist()
        {
            OpenUserCollection(0);
        }

        public void OpenHistory()
        {
            OpenUserCollection(1);
        }

        private void OpenUserCollection(int collectionIndex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                shelltab_3.CurrentItem = shelltab_3.Items[collectionIndex];
                shelltabbar.CurrentItem = shelltab_3;
            });
        }

        //protected override void OnNavigating(ShellNavigatingEventArgs args)
        //{
        //    base.OnNavigating(args);

        //    // Detect if the user clicked a tab to switch sections
        //    if (args.Source == ShellNavigationSource.ShellSectionChanged)
        //    {
        //        // Safe and direct way to check the currently active page on screen
        //        if (Shell.Current.CurrentPage is Movieverse.Pages.SearchPage searchPage)
        //        {
        //            if (searchPage.BindingContext is SearchViewModel viewModel)
        //            {
        //                viewModel.SearchQuery = string.Empty;
        //            }
        //        }
        //    }
        //}
    }
}
