#if ANDROID
using Plugin.AdMob.Platforms.Android;

namespace Android.Runtime
{
    static class Extensions
    {
        public static T JavaCast<T>(this object value) => (T)value;
    }
}

namespace Google.Android.Libraries.Ads.Mobile.Sdk
{
    static class MobileAds { public static object? RequestConfiguration; }
    class RequestConfiguration
    {
        public class Builder
        {
            public void ApplyGlobalAdConfiguration() { }
            public object Build() => new();
        }
    }
}

namespace Google.Android.Libraries.Ads.Mobile.Sdk.Common
{
    class AdRequest { public class Builder(string id) { public string Build() => id; } }
}

namespace Google.Android.Libraries.Ads.Mobile.Sdk.Interstitial
{
    class IInterstitialAd
    {
        public FullScreenContentCallback? AdEventCallback;
        public void Show(object activity) { }
    }

    static class InterstitialAd
    {
        public static void Load(string id, AdLoadCallback callback)
        {
            AdMobInitializer.Send(id);
            callback.Complete(new IInterstitialAd());
        }
    }
}

namespace Plugin.AdMob.Platforms.Android
{
    class ActivityStateManager
    {
        public static ActivityStateManager Default => new();
        public object GetCurrentActivity() => new();
    }

    class AdLoadCallback
    {
        public event EventHandler<object>? Loaded;
        public event EventHandler<Exception>? Failed;
        public void Complete(object ad) => Loaded?.Invoke(this, ad);
    }

    class FullScreenContentCallback
    {
        public event EventHandler? AdShowed, AdImpression, AdClicked, AdDismissed;
        public event EventHandler<Exception>? AdFailedToShow;
    }
}
#endif
