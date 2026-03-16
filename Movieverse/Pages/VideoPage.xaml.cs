namespace Movieverse.Pages;

public partial class VideoPage
{
    private readonly FullScreenImagePageModel _vm;

    public VideoPage(FullScreenImagePageModel viewModel)
    {
        BindingContext = viewModel;
        _vm = viewModel;
        InitializeComponent();
    }

    private async void Wv_OnLoaded(object sender, EventArgs e)
    {
#if ANDROID
        if (sender is Microsoft.Maui.Controls.WebView view && view.Handler?.PlatformView is Android.Webkit.WebView webview)
        {
            // 1. Give the UI thread a breath (prevents the 'Davey!' hang)
            await Task.Delay(500);

            // 2. Setup high-trust environment
            webview.Settings.JavaScriptEnabled = true;
            webview.Settings.DomStorageEnabled = true;
            webview.Settings.MediaPlaybackRequiresUserGesture = false;

            // Use a Desktop string - YouTube is less aggressive with security challenges for Desktop browsers
            webview.Settings.UserAgentString = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36";

            // 3. Clear previous block-states
            webview.ClearCache(true);

            // 4. Form the URL with explicit origin
            string videoId = _vm.ImagePath;
            string url = $"https://www.youtube.com/{videoId}?autoplay=1&mute=1&enablejsapi=1&origin=https://www.youtube.com";

            // 5. Inject the Referer header (The fix for Error 152/153)
            var headers = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Referer", "https://www.youtube.com" }
        };

            webview.LoadUrl(url, headers);
        }
#endif
    }







}