using Android.App;
using Android.Content.PM;
using Microsoft.Maui.Authentication;

namespace Movieverse.Platforms.Android
{
    [Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
    [IntentFilter(
        new[] { global::Android.Content.Intent.ActionView },
        Categories = new[] { global::Android.Content.Intent.CategoryDefault, global::Android.Content.Intent.CategoryBrowsable },
        DataScheme = "com.googleusercontent.apps.282538555491-nt09efdcsqlhgjpfsnkmqbukt8qnb081")]
    public class WebAuthenticatorCallbackActivity : WebAuthenticatorCallbackActivity
    {
    }
}