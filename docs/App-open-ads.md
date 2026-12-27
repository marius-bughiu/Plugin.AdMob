App open ads are displayed using the `IAppOpenAdService` service. The service is registered by the plugin and can be either injected or retrieved from the service provider as follows:

```
var appOpenAdService = IPlatformApplication.Current.Services.GetRequiredService<IAppOpenAdService>();
```

For a service-managed ad, call `PrepareAd(adUnitId)` or use `PrepareAd()` with `AdConfig.DefaultAppOpenAdUnitId`. Check `IsAdLoaded` before calling `ShowAd()`. The example below uses `CreateAd()` instead so it can observe dismissal and failed shows.

## Show an ad on return

On Android and iOS, use the [MAUI window lifecycle](https://learn.microsoft.com/dotnet/maui/fundamentals/app-lifecycle). Record a background transition in `Stopped` and check for a ready ad on the next `Activated`. This skips first launch and ordinary focus changes. If loading finishes later, save the ad for another return.

Create one `ReturnAd` per window and call `Attach(window, canShow)` once from `CreateWindow`. Pass the injected `IAppOpenAdService` to the constructor. Use `AdConfig.UseTestAdUnitIds = true` in a test app. Otherwise configure a default app open unit.

`canShow` is your app's check. This example requires an ad-free loading screen at both departure and return. Return false during another full-screen ad, on a page with banners or native ads, or immediately before or after another ad. Track the other formats in your app and check `IsShowing` before presenting another full-screen ad. See [Google's placement guidance](https://support.google.com/admob/answer/9341964).

```csharp
using System;
using System.Diagnostics;
using Microsoft.Maui.Controls;
using Plugin.AdMob;
using Plugin.AdMob.Services;

public sealed class ReturnAd(IAppOpenAdService service)
{
    private IAppOpenAd? current;
    private bool loading;
    private bool eligible;
    public bool IsShowing { get; private set; }

    public void Attach(Window window, Func<bool> canShow)
    {
        window.Stopped += (_, _) => eligible = !IsShowing && canShow();
        window.Activated += (_, _) =>
        {
            if (!eligible) return;
            eligible = false;
            if (IsShowing || !canShow() || loading) return;

            var ad = current;
            if (ad is null || !ad.IsLoaded)
            {
                Preload();
                return;
            }

            IsShowing = true;
            try { ad.Show(); }
            catch (Exception error) when (current == ad && IsShowing)
            {
                Debug.WriteLine(error.Message);
                current = null;
                IsShowing = false;
            }
        };
        window.Destroying += (_, _) =>
        {
            eligible = IsShowing = false;
            current = null;
        };
        Preload();
    }

    private void Preload()
    {
        var ad = service.CreateAd();
        current = ad;
        loading = true;
        ad.OnAdLoaded += (_, _) => { if (current == ad) loading = false; };
        ad.OnAdFailedToLoad += (_, error) =>
        {
            if (current != ad || !loading) return;
            Debug.WriteLine(error.Message);
            loading = false;
            current = null;
        };
        ad.OnAdDismissed += (_, _) => Finish(ad);
        ad.OnAdFailedToShow += (_, error) =>
        {
            Debug.WriteLine(error.Message);
            Finish(ad);
        };
        ad.Load();
    }

    private void Finish(IAppOpenAd ad)
    {
        if (current != ad || !IsShowing) return;
        IsShowing = false;
        Preload();
    }
}
```

A dismissal or reported show failure prepares a fresh instance. After a load failure or a synchronous exception from `Show()`, the next eligible return retries the load. If the platform never reports an outcome, `IsShowing` stays true until the window is destroyed. The service's `ShowAd()` guard applies to its own prepared ad. It cannot coordinate separate instances or other formats.

Try a first launch, a return after loading, a repeat activation without backgrounding and a return from another ad. Only the return with a ready ad on an eligible screen should show one.

## Interface

```
public interface IAppOpenAdService
{
    bool IsAdLoaded { get; }

    IAppOpenAd CreateAd(string? adUnitId = null);

    void PrepareAd(string? adUnitId = null);

    void ShowAd();

    event EventHandler OnAdLoaded;

    event EventHandler<IAdError> OnAdFailedToLoad;
}
```

| Property | Description |
| --- | --- |
| `IsAdLoaded` | True when an ad is ready to be presented to the user. Turns false once the ad is shown or expires (4 hours after loading). |

| Event | Description |
| --- | --- |
| `OnAdLoaded` | Raised when an ad is loaded, after calling PrepareAd. You can now call ShowAd to present the ad to the user. Note: This is not a catch-all event handler. When using CreateAd, you should register to the ad loaded event handler of the IAppOpenAd returned by the method. |
| `OnAdFailedToLoad` | Raised when the ad requested by PrepareAd fails to load, with the reason in `IAdError.Message`. Like `OnAdLoaded`, it isn't raised for ads created with CreateAd: subscribe to the `OnAdFailedToLoad` event of the `IAppOpenAd` returned by the method. |

| Method | Description |
| --- | --- |
| `PrepareAd` | Preloads an app open ad using the provided `adUnitId`. If no `adUnitId` is provided, it will use configured default -  `AdConfig.DefaultAppOpenAdUnitId`. If consent doesn't allow ad requests yet, the ad loads as soon as it does. |
| `ShowAd` | Displays the app open ad which was prepared when `PrepareAd` was called. If no ad was prepared, nothing will be shown. |
| `CreateAd` | Creates an app open ad instance which you can use to preload and show later on. This enables you to preload multiple app open ads at the same time, using different ad unit IDs. If no `adUnitId` is provided, it will use configured default -  `AdConfig.DefaultAppOpenAdUnitId`. Calling `Load()` on it before consent allows ad requests waits and requests the ad once consent allows it. |

## Ad instance API (`IAppOpenAd`)

If you need full control (including per-ad event handling), use `CreateAd(...)` and subscribe to the returned `IAppOpenAd` events:

```
public interface IAppOpenAd
{
    string AdUnitId { get; }
    bool IsLoaded { get; }

    event EventHandler OnAdLoaded;
    event EventHandler<IAdError> OnAdFailedToLoad;
    event EventHandler OnAdShowed;
    event EventHandler<IAdError> OnAdFailedToShow;
    event EventHandler OnAdImpression;
    event EventHandler OnAdClicked;
    event EventHandler OnAdDismissed;

    void Load();
    void Show();
}
```

If sending the ad request throws, for example inside the Google Mobile Ads SDK, `Load()` doesn't throw: it raises `OnAdFailedToLoad` with the exception's type and message in `IAdError.Message`. `PrepareAd` reports it through the service's `OnAdFailedToLoad`.
