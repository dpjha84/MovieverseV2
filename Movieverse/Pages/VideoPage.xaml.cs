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

    private void Wv_OnLoaded(object sender, EventArgs e)
    {
#if ANDROID
        var view = sender as WebView;
        var handler = view?.Handler;
        var webview = handler?.PlatformView as Android.Webkit.WebView;
        if (webview is not null)
        {
            webview.Settings.MediaPlaybackRequiresUserGesture = false;
            webview.LoadUrl($"https://www.youtube.com/embed/{_vm.ImagePath}?autoplay=1");
        }
#endif
    }
}