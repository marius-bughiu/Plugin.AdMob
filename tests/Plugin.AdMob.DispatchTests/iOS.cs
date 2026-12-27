#if IOS
using Foundation;
using Plugin.AdMob.Platforms.iOS;

namespace Foundation
{
    class NSError { public string DebugDescription => "Synthetic error"; }
}

namespace Google.MobileAds
{
    class MobileAds
    {
        public static MobileAds SharedInstance => new();
        public MobileAds RequestConfiguration => this;
        public void ApplyGlobalAdConfiguration() { }
    }

    class Request { public static Request GetDefaultRequest() => new(); }
    class Failure : EventArgs { public NSError Error => new(); }

    class InterstitialAd
    {
        public event EventHandler? PresentedContent, RecordedImpression, RecordedClick, DismissedContent;
        public event EventHandler<Failure>? FailedToPresentContent;
        public void Present(object? controller) { }

        public static void Load(string id, Request request, Action<InterstitialAd, NSError?> complete)
        {
            AdMobInitializer.Send(id);
            complete(new(), null);
        }
    }
}
#endif
