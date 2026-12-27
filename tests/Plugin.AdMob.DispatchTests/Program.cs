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

// A queued ad can lose eligibility and hit a throwing provider when it
// subscribes again. The initializer must still be able to report the failure.
var broken = new Consent();
var pending = new InterstitialAdService(broken);
var recheckFailures = 0;
pending.OnAdFailedToLoad += (_, _) => recheckFailures++;
pending.PrepareAd("failed recheck");
broken.Update(false);
broken.AfterRead = () => broken.AfterRead = () => throw new InvalidOperationException("recheck");

consent.Update(false);
AdMobInitializer.Complete();
broken.Update(true);
Check(recheckFailures == 1 && broken.Subscribers == 0, "queued recheck failure reported once");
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

// A caller can keep the ad passed to the service's failure event and retry it
// later. That retry belongs to the old instance, not the next PrepareAd call.
var start = AdMobInitializer.Loads.Count;
var owner = new InterstitialAdService(consent);
IInterstitialAd? previous = null;
var observed = new List<string>();
owner.OnAdFailedToLoad += (sender, _) => previous = (IInterstitialAd)sender!;
owner.OnAdLoaded += (sender, _) => observed.Add(((IInterstitialAd)sender!).AdUnitId);
consent.Update(true);
AdMobInitializer.ThrowOnLoad = true;
owner.PrepareAd("failed");
AdMobInitializer.ThrowOnLoad = false;
Check(previous is not null, "failed service ad returned to caller");
consent.Update(false);
owner.PrepareAd("current");
previous!.Load();
Check(!owner.IsAdLoaded && !previous.IsLoaded, "both loads wait for eligibility");
consent.Update(true);
Check(owner.IsAdLoaded && observed.SequenceEqual(["current"]), "retry cannot replace the service request");
Check(previous.IsLoaded && consent.Subscribers == 0, "old instance retries independently");
Check(AdMobInitializer.Loads.Skip(start).Order().SequenceEqual(["current", "failed", "failed"]), "each request sent once");

// Model a grant after a stale read, without requiring a second update.
var race = new Consent();
var delayed = new InterstitialAdService(race);
race.Update(false);
race.AfterRead = () => race.Update(true);
delayed.PrepareAd("granted");
Check(delayed.IsAdLoaded && race.Subscribers == 0, "a grant during the eligibility check is sufficient");

// A newer preparation can also arrive before an earlier check returns.
race.Update(false);
race.AfterRead = () => delayed.PrepareAd("newer");
delayed.PrepareAd("older");
Check(race.Subscribers == 1, "only the newer preparation waits");
race.Update(true);
Check(delayed.IsAdLoaded && AdMobInitializer.Loads[^1] == "newer" && race.Subscribers == 0, "latest preparation wins");

// A failed eligibility check must not leave the failed action subscribed.
race.AfterRead = () => throw new InvalidOperationException("test eligibility error");
try
{
    delayed.PrepareAd("error");
    Check(false, "expected the eligibility error");
}
catch (InvalidOperationException ex) when (ex.Message == "test eligibility error")
{
    Check(race.Subscribers == 0, "a failed check leaves no subscriber");
}
race.Update(true);
Check(!AdMobInitializer.Loads.Contains("error"), "failed preparation did not run later");
Console.WriteLine("Dispatch checks passed.");

static void Check(bool success, string scenario)
{
    if (!success)
        throw new Exception($"{scenario}: [{string.Join(", ", AdMobInitializer.Loads)}]");
}

sealed class Consent : IAdConsentService
{
    private bool _allowed = true;
    public Action? AfterRead { get; set; }
    public bool CanRequestAds()
    {
        var answer = _allowed;
        var callback = AfterRead;
        AfterRead = null;
        callback?.Invoke();
        return answer;
    }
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
