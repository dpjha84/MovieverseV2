namespace Movieverse.Pages;

public partial class VideoPage
{
    private readonly FullScreenImagePageModel _vm;
    private readonly TrailerAdService _trailerAdService;
    private bool _fallbackTriggered = false;
    private bool _videoLoaded = false;

    public VideoPage(FullScreenImagePageModel viewModel, TrailerAdService trailerAdService)
    {
        BindingContext = viewModel;
        _vm = viewModel;
        _trailerAdService = trailerAdService;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_videoLoaded) return; // prevent double load on re-appearing
        _videoLoaded = true;

        // Request silently — don't block or check the result
        // Video plays either way, audio just may not work if denied
        //_ = Permissions.RequestAsync<Permissions.Microphone>();
        bool adShown = _trailerAdService.OnTrailerStarting();
        if (adShown)
        {
            // Wait max 30 seconds for ad dismissal — safety net against hanging
            var adTask = _trailerAdService.WaitForAdDismissedAsync();
            await Task.WhenAny(adTask, Task.Delay(TimeSpan.FromSeconds(30)));
        }

        LoadVideo(_vm.ImagePath);
    }

    private void LoadVideo(string videoId)
    {
        // youtube-nocookie.com bypasses most embedding restrictions
        var isPlaylist = videoId.StartsWith("PL") || videoId.StartsWith("RD") ||
                         videoId.StartsWith("UU") || videoId.StartsWith("FL") ||
                         videoId.StartsWith("OL") || videoId.StartsWith("LL");

        var embedSrc = isPlaylist
            ? $"https://www.youtube-nocookie.com/embed/videoseries?list={videoId}&autoplay=1&rel=0&modestbranding=1"
            : $"https://www.youtube-nocookie.com/embed/{videoId}?autoplay=1&rel=0&modestbranding=1&playsinline=1";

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
    .container {{
      display: flex;
      align-items: center;
      justify-content: center;
      width: 100%; height: 100%;
    }}
    iframe {{
      width: 100%;
      aspect-ratio: 16/9;
      border: none;
    }}
  </style>
</head>
<body>
  <div class='container'>
    <iframe
      src='{embedSrc}'
      referrerpolicy='strict-origin'
      allow='autoplay; fullscreen; encrypted-media'
      allowfullscreen>
    </iframe>
  </div>
</body>
</html>";

        wv.Source = new HtmlWebViewSource
        {
            Html = html,
            BaseUrl = "https://www.youtube-nocookie.com"
        };
    }

    private void OnNavigating(object sender, WebNavigatingEventArgs e)
    {
        Loader.IsVisible = true;
        Loader.IsRunning = true;
        ErrorView.IsVisible = false;
    }

    private async void OnNavigated(object sender, WebNavigatedEventArgs e)
    {
        Loader.IsVisible = false;
        Loader.IsRunning = false;

        // Detect failure and trigger fallback
        if (e.Result == WebNavigationResult.Failure && !_fallbackTriggered)
        {
            await TriggerFallbackAsync();
        }
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        await Shell.Current.Navigation.PopAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        Shell.Current.GoToAsync("..");
        return true;
    }

    private async Task TriggerFallbackAsync()
    {
        if (_fallbackTriggered) return;
        _fallbackTriggered = true;

        var appUri = new Uri($"vnd.youtube:{_vm.ImagePath}");
        var webUri = new Uri($"https://www.youtube.com/watch?v={_vm.ImagePath}");

        if (await Launcher.CanOpenAsync(appUri))
        {
            await Launcher.OpenAsync(appUri);
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            ErrorView.IsVisible = true;
        }
    }

    private async void OnOpenYouTubeClicked(object sender, EventArgs e)
    {
        var uri = new Uri($"https://www.youtube.com/watch?v={_vm.ImagePath}");
        await Launcher.OpenAsync(uri);
        await Shell.Current.GoToAsync("..");
    }
}