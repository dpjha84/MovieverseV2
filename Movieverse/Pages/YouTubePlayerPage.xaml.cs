namespace Movieverse;

public partial class YouTubePlayerPage : ContentPage
{
    public YouTubePlayerPage(string videoId)
    {
        InitializeComponent();
        LoadVideo(videoId);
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
    * {{
      margin: 0;
      padding: 0;
      box-sizing: border-box;
    }}
    html, body {{
      width: 100%;
      height: 100%;
      background: #000;
      overflow: hidden;
    }}
    .video-container {{
      position: relative;
      width: 100%;
      padding-bottom: 56.25%; /* 16:9 aspect ratio */
      height: 0;
      top: 50%;
      transform: translateY(-50%);
    }}
    iframe {{
      position: absolute;
      top: 0;
      left: 0;
      width: 100%;
      height: 100%;
      border: none;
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

        // BaseUrl = youtube.com is the critical fix for Error 153.
        // Without this the WebView loads from a file:// origin which
        // YouTube rejects and returns Error 153.
        YoutubeWebView.Source = new HtmlWebViewSource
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
}
