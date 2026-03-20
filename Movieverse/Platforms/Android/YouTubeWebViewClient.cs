using Android.Webkit;
using Microsoft.Maui.Handlers;

namespace Movieverse.Platforms.Android;

public class YouTubeWebViewClient : WebViewClient
{
    private const string Referrer = "https://www.youtube-nocookie.com";
    private readonly IWebViewHandler _handler;

    public YouTubeWebViewClient(IWebViewHandler handler)
    {
        _handler = handler;
    }

    public override bool ShouldOverrideUrlLoading(
        global::Android.Webkit.WebView? view,
        IWebResourceRequest? request)
    {
        var url = request?.Url?.ToString() ?? "";

        if (url.Contains("youtube") || url.Contains("youtu.be"))
        {
            view?.LoadUrl(url, new Dictionary<string, string>
            {
                { "Referer", Referrer }
            });
            return true;
        }

        return false;
    }

    public override void OnPageStarted(
        global::Android.Webkit.WebView? view,
        string? url,
        global::Android.Graphics.Bitmap? favicon)
    {
        base.OnPageStarted(view, url, favicon);
        _handler.VirtualView?.Navigating(
            WebNavigationEvent.NewPage,
            url ?? "");
    }

    public override void OnPageFinished(
        global::Android.Webkit.WebView? view,
        string? url)
    {
        base.OnPageFinished(view, url);
        _handler.VirtualView?.Navigated(
            WebNavigationEvent.NewPage,
            url ?? "",
            WebNavigationResult.Success);
    }

    public override void OnReceivedError(
        global::Android.Webkit.WebView? view,
        IWebResourceRequest? request,
        WebResourceError? error)
    {
        base.OnReceivedError(view, request, error);

        // Only handle errors for the main frame, not sub-resources
        if (request?.IsForMainFrame == true)
        {
            _handler.VirtualView?.Navigated(
                WebNavigationEvent.NewPage,
                request.Url?.ToString() ?? "",
                WebNavigationResult.Failure);
        }
    }
}