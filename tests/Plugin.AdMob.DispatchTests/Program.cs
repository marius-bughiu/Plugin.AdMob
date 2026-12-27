using Plugin.AdMob;
using Plugin.AdMob.Configuration;
using Plugin.AdMob.Services;
#if ANDROID
using Plugin.AdMob.Platforms.Android;
#else
using Plugin.AdMob.Platforms.iOS;
#endif

var consent = new Consent();
var service = new InterstitialAdService(consent);
var direct = service.CreateAd("direct");
int prepared = 0, loaded = 0, failures = 0;
service.OnAdLoaded += (_, _) => prepared++;
direct.OnAdLoaded += (_, _) => loaded++;
direct.OnAdFailedToLoad += (_, _) => failures++;

var replacement = new InterstitialAdService(consent);
replacement.PrepareAd("superseded");

service.PrepareAd("old");
service.PrepareAd("service");
direct.Load();
Check(AdMobInitializer.Loads.Count == 0, "queued until initialization");

consent.Update(false);
AdMobInitializer.Complete();
Check(AdMobInitializer.Loads.Count == 0, "eligibility revoked during initialization");

replacement.PrepareAd("latest");
consent.Update(false);
consent.Update(true);
consent.Update(true);
Check(AdMobInitializer.Loads.Order().SequenceEqual(["direct", "latest", "service"]), "only current loads resume once");
Check(prepared == 1 && loaded == 1 && service.IsAdLoaded && direct.IsLoaded, "independent load events");

consent.Update(false);
direct.Load();
direct.Load();
Check(AdMobInitializer.Loads.Count == 3, "initially blocked");
AdMobInitializer.ThrowOnLoad = true;
consent.Update(true);
AdMobInitializer.ThrowOnLoad = false;
Check(failures == 1 && loaded == 1, "deferred send error reported once");
direct.Load();
Check(loaded == 2, "immediate retry after error");

consent.Update(false);
AdConfig.DisableConsentCheck = true;
direct.Load();
Check(loaded == 3 && consent.Subscribers == 0, "explicit opt-out");
AdConfig.DisableConsentCheck = false;
Console.WriteLine("Dispatch checks passed.");

static void Check(bool success, string scenario)
{
    if (!success)
        throw new Exception($"{scenario}: [{string.Join(", ", AdMobInitializer.Loads)}]");
}

sealed class Consent : IAdConsentService
{
    private bool _allowed = true;
    public bool CanRequestAds() => _allowed;
    public int Subscribers => OnConsentInfoUpdated?.GetInvocationList().Length ?? 0;
    public event EventHandler<IConsentInformation?>? OnConsentInfoUpdated;
    public event EventHandler<IConsentError>? OnConsentInfoFailedToUpdate;
    public event EventHandler? OnConsentFormDismissed;
    public event EventHandler<IConsentError>? OnConsentFormError;

    public void Update(bool allowed)
    {
        _allowed = allowed;
        var notify = OnConsentInfoUpdated;
        notify?.Invoke(this, null);
        notify?.Invoke(this, null); // Replay even if the first notification unsubscribed.
    }
}
