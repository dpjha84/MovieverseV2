#if ANDROID
using Plugin.AdMob;
using Plugin.AdMob.Services;
using System.Diagnostics;
#endif

public class TrailerAdService
{
#if ANDROID
    private IInterstitialAdService _interstitialAdService;
    private IInterstitialAd _currentAd;
    private readonly IServiceProvider _serviceProvider;
#endif
    private const int ShowEveryNTrailers = 2;
    private int _trailerPlayCount = 0;
    private TaskCompletionSource<bool> _adDismissedTcs;
    private bool _initialized = false;

    public TrailerAdService(IServiceProvider serviceProvider)
    {
#if ANDROID
        _serviceProvider = serviceProvider;
#endif
    }

    private void EnsureInitialized()
    {
#if ANDROID
        if (_initialized) return;
        _interstitialAdService = _serviceProvider.GetService<IInterstitialAdService>();
        if (_interstitialAdService != null)
        {
            LoadNextAd();
            _initialized = true;
        }
#endif
    }

    public bool OnTrailerStarting()
    {
        EnsureInitialized();
        _trailerPlayCount++;
#if ANDROID
        if (_trailerPlayCount % ShowEveryNTrailers == 0
            && _currentAd != null && _currentAd.IsLoaded)
        {
            _adDismissedTcs = new TaskCompletionSource<bool>();
            _currentAd.Show();
            return true;
        }
#endif
        return false;
    }

    private void LoadNextAd()
    {
#if ANDROID
        if (_interstitialAdService == null) return;
        _currentAd = _interstitialAdService.CreateAd();
        _currentAd.OnAdDismissed += (s, e) =>
        {
            _adDismissedTcs?.TrySetResult(true);
            LoadNextAd();
        };
        _currentAd.OnAdFailedToLoad += (s, e) =>
        {
            Debug.WriteLine("TrailerAdService: Ad failed to load");
        };
        _currentAd.Load();
#endif
    }

    public Task WaitForAdDismissedAsync() =>
        _adDismissedTcs?.Task ?? Task.CompletedTask;

    public void ResetTrailerCounter() =>
        _trailerPlayCount = 0;
}