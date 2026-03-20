namespace Movieverse.Pages;

public partial class VideoPage
{
    private readonly FullScreenImagePageModel _vm;
    private bool _videoLoaded = false;

    public VideoPage(FullScreenImagePageModel viewModel)
    {
        BindingContext = viewModel;
        _vm = viewModel;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        //if (_videoLoaded) return;

        //await Permissions.RequestAsync<Permissions.Microphone>();

        //bool isEmbeddable = await CheckEmbeddable(_vm.ImagePath);

        //// ADD THESE TWO LINES
        //System.Diagnostics.Debug.WriteLine($"[VideoPage] VideoId: {_vm.ImagePath}");
        //System.Diagnostics.Debug.WriteLine($"[VideoPage] IsEmbeddable: {isEmbeddable}");

        //if (isEmbeddable)
        //{
        //    LoadVideo(_vm.ImagePath);
        //    _videoLoaded = true;
        //}
        //else
        //{
            await OpenInYouTubeApp(_vm.ImagePath);
        //}
    }

    private async Task<bool> CheckEmbeddable(string videoId)
    {
        try
        {
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(5);
            var url = $"https://www.youtube.com/oembed?url=https://www.youtube.com/watch?v={videoId}&format=json";
            var response = await client.GetAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            // If check fails, try loading anyway
            return true;
        }
    }

    private async Task OpenInYouTubeApp(string videoId)
    {
        var youtubeAppUri = new Uri($"vnd.youtube:{videoId}");
        var youtubeWebUri = new Uri($"https://www.youtube.com/watch?v={videoId}");

        // Try opening YouTube app first, fall back to browser
        if (await Launcher.CanOpenAsync(youtubeAppUri))
            await Launcher.OpenAsync(youtubeAppUri);
        else
            await Launcher.OpenAsync(youtubeWebUri);

        // Go back since we're leaving the app
        //await Shell.Current.GoToAsync("..");
    }

    private void LoadVideo(string videoId)
    {
        var html = $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='utf-8'/>
  <meta name='viewport'
        content='width=device-width, initial-scale=1.0,
                 maximum-scale=1.0, user-scalable=no'/>
  <style>
    * {{ margin: 0; padding: 0; box-sizing: border-box; }}
    html, body {{
      width: 100%; height: 100%;
      background: #000; overflow: hidden;
    }}
    .video-container {{
      position: relative; width: 100%;
      padding-bottom: 56.25%; height: 0;
      top: 50%; transform: translateY(-50%);
    }}
    iframe {{
      position: absolute; top: 0; left: 0;
      width: 100%; height: 100%; border: none;
    }}
  </style>
</head>
<body>
  <div class='video-container'>
    <iframe
      src='https://www.youtube.com/embed/{videoId}?autoplay=1&enablejsapi=1&origin=https://www.youtube.com&rel=0&playsinline=1&modestbranding=1'
      referrerpolicy='strict-origin'
      allow='autoplay; fullscreen; encrypted-media; picture-in-picture'
      allowfullscreen>
    </iframe>
  </div>
</body>
</html>";

        wv.Source = new HtmlWebViewSource
        {
            Html = html,
            BaseUrl = "https://www.youtube.com"
        };
    }

    private void OnNavigating(object sender, WebNavigatingEventArgs e)
    {
        Loader.IsVisible = true;
        Loader.IsRunning = true;
    }

    private void OnNavigated(object sender, WebNavigatedEventArgs e)
    {
        Loader.IsVisible = false;
        Loader.IsRunning = false;
    }

    //    private void Wv_OnLoaded(object sender, EventArgs e)
    //    {
    //#if ANDROID
    //        var view = sender as WebView;
    //        var handler = view?.Handler;
    //        var webview = handler?.PlatformView as Android.Webkit.WebView;
    //        if (webview is not null)
    //        {
    //            webview.Settings.MediaPlaybackRequiresUserGesture = false;
    //            webview.LoadUrl($"https://www.youtube.com/embed/{_vm.ImagePath}?autoplay=1");
    //        }
    //#endif
    //    }
}