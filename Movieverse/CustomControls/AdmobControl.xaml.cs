namespace Movieverse.CustomControls;

public partial class AdmobControl : ContentView
{
    public AdmobControl()
    {
        InitializeComponent();

#if ANDROID
        var bannerAd = new Plugin.AdMob.BannerAd
        {
            AdUnitId = "ca-app-pub-9351754143985661/7910003742"
        };
        AdContainer.Children.Add(bannerAd);
#endif
    }
}