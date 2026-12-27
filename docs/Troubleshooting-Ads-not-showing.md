## Troubleshooting (Ads not showing)

## First banner stays empty

Start with the [test banner](Setup.md#first-test-ad). A blank space alone doesn't tell you whether an ad was requested.

1. **Check the installed app's configuration.** In the merged Android manifest, look for `com.google.android.gms.ads.APPLICATION_ID` under `<application>`. In the built iOS `Info.plist`, look for `GADApplicationIdentifier`. Both need the platform's **app ID** (`~`). A banner **ad unit ID** (`/`) goes on the banner or in [configuration](Configuration.md). `UseTestAdUnitIds` supplies only the latter. A missing app ID can leave Android silent or [stop iOS at launch](Troubleshooting-iOS.md).
2. **Check that the banner is on the visible page.** Keep it visible while it loads and give it room. See [banner troubleshooting](Troubleshooting-Banner-ads.md).
3. **Check consent before diagnosing ad delivery.** With the default `UseAdMob()`, the plugin waits for `IAdConsentService.CanRequestAds()`. An unresolved form or failed update can leave this false, so there may be no ad failure event yet. Leave consent handling enabled.

### Trace consent in a test build

In `MauiProgram.cs`, add `using Plugin.AdMob.Services;` and temporarily replace `return builder.Build();` with the following. This observes the automatic flow without requesting consent a second time.

```csharp
var app = builder.Build();
#if DEBUG && (ANDROID || IOS)
var consent = app.Services.GetRequiredService<IAdConsentService>();
void TraceConsent(string stage) =>
    Console.WriteLine($"UMP {stage}, can request ads = {consent.CanRequestAds()}");

consent.OnConsentInfoUpdated += (_, _) => TraceConsent("updated");
consent.OnConsentInfoFailedToUpdate += (_, _) => TraceConsent("update failed");
consent.OnConsentFormDismissed += (_, _) => TraceConsent("form dismissed");
consent.OnConsentFormError += (_, _) => TraceConsent("form error");
#endif
return app;
```

A first `false` can be normal. Complete any form and check again. A previous session may allow requests even if the latest update fails. For your own app ID, check that the right messages are published in AdMob. See [Consent](Consent.md) and Google's UMP guides for [Android](https://developers.google.com/admob/android/privacy) and [iOS](https://developers.google.com/admob/ios/privacy).

Once requests are allowed, check [SDK initialization](Setup.md#initialization) and listen for `OnAdLoaded` or `OnAdFailedToLoad`. A successful consent update alone doesn't mean a banner loaded.

## Only test ads show, or real ads never show in release

### Symptoms

- Test ads show, but real ads do not.
- Real ads do not show immediately after creating or re-activating an AdMob app/account.

### Root cause

For new apps / new or re-activated AdMob accounts, it can take time for real ads to start serving (inventory / account readiness).

### Fix / mitigation

- Verify you are using real **Ad Unit IDs** (not Google test IDs).
- Ensure `AdConfig.UseTestAdUnitIds` is `false` when testing real ads.
- Wait and test again later if the AdMob app/account is new or was recently re-activated.

### Related issues

- [`#11`](https://github.com/marius-bughiu/Plugin.AdMob/issues/11) (real ads not showing; resolved after AdMob account/app became ready)

## "No ad to show" / "No fill" — the request succeeds but no ad appears

### Symptoms

- Ads (banner, interstitial, native, ...) don't appear, with no obvious error.
- It can affect **every** ad format at once, and can happen even with Google's **test/demo ad unit IDs**.

### Root cause

The ad request reached Google's servers and Google returned **no ad to serve** — a *no-fill*. This is a serving/inventory condition on Google's side, **not** a bug in your app or the plugin. It is common and expected transiently, including on Google's demo ad units.

### How to verify

Handle `OnAdFailedToLoad` and inspect `IAdError.Message`. The published 11.0.0 and 10.0.130 packages omit the plugin's `Debug.WriteLine` ad error messages even when your app is built in Debug. For a banner, import `Plugin.AdMob` in the page's code-behind and add the event to the existing control.

The current MAUI templates enable nullable reference types. In those projects use `object? sender` in the handler below to match `EventHandler<IAdError>` and avoid CS8622.

```xml
<admob:BannerAd OnAdFailedToLoad="Banner_OnAdFailedToLoad" />
```
```csharp
private void Banner_OnAdFailedToLoad(object sender, IAdError e)
    => Console.WriteLine($"[AdMob] load failed: {e.Message}");
```

The same `OnAdFailedToLoad` event exists on `InterstitialAd`, `RewardedAd`, `RewardedInterstitialAd`, `AppOpenAd`, and `NativeAdView` / `INativeAd`, and on the interstitial, rewarded, rewarded interstitial and app open ad services for ads loaded with `PrepareAd()`. Use `Console.WriteLine` (not `Debug.WriteLine`) if you need the output to reach a physical device's console.

**Read the message.** A no-fill looks like:

- **iOS:** `Request Error: No ad to show.` (`Error Domain=com.google.admob Code=1`)
- **Android:** `No fill.` (error code `3`)

Crucially, the error's response info includes a **`Response ID`** (e.g. `Response ID: Q8pfav...`). A populated Response ID confirms the request completed a round-trip to Google and Google chose not to serve — so it is a genuine no-fill, **not** a network block, a missing `GADApplicationIdentifier`, or a consent problem (a DNS/ad blocker would fail before any Response ID, and a consent block would keep `CanRequestAds()` `false` so no request is issued at all).

### Fix / mitigation

- **Retry later.** Demo/test no-fills usually clear on their own within hours; add retry-with-backoff for production.
- **Confirm consent first:** `IAdConsentService.CanRequestAds()` must be `true` before a request is even sent (see [Consent](Consent.md)).
- **For real ad units:** new or low-traffic apps, restricted regions, or limited/non-personalized consent all reduce fill; a demo-unit no-fill does not affect your real units, so test those separately.

## Full-screen test ads fail on an Android emulator (banners work)

Interstitial, rewarded, and app open test ads can fail with `Ad failed to load : 3` ("No fill.") on emulators running with software GPU rendering, while banner test ads load fine. Run the emulator with hardware graphics acceleration. See [Troubleshooting-Android](Troubleshooting-Android.md#full-screen-test-ads-fail-with-no-fill-on-emulators-banners-work) for details.

## Ads not loading in sample or on real device

### Symptoms

- Sample app runs but ads don’t load on a real device.

### Fix / mitigation

- Register your device as a test device during testing:

```
AdConfig.AddTestDevice("<your-device-id>");
```

- Prefer using `AdConfig.UseTestAdUnitIds = true` while integrating.

### Related issues

- [`#6`](https://github.com/marius-bughiu/Plugin.AdMob/issues/6) (sample app + device testing guidance)
