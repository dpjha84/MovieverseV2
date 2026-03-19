namespace Movieverse.CustomControls;

public partial class AdmobControl : ContentView
{
    public AdmobControl()
    {
        InitializeComponent();

#if !NET10_0 // Only runs when NOT building for unit tests
        var bannerAd = new Plugin.AdMob.BannerAd
        {
            AdUnitId = "ca-app-pub-9351754143985661/7910003742"
        };
        AdContainer.Children.Add(bannerAd);
#endif
    }
}