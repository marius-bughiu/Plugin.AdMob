Interstitial ads are displayed using the `IInterstitialAdService` service. The service is registered by the plugin and can be either injected or retrieved from the service provider as follows:

```
var interstitialAdService = IPlatformApplication.Current.Services.GetRequiredService<IInterstitialAdService>();
```

To preload, call `PrepareAd(adUnitId)` or use `PrepareAd()` with `AdConfig.DefaultInterstitialAdUnitId`. At a natural break, call `ShowAd()` if `IsAdLoaded` is true.

## Continue after a full-screen ad

Use `PrepareAd()` and `ShowAd()` if you only need load events. To resume a game when the ad closes or fails to appear, call `CreateAd()` instead. Keep that instance, subscribe on it and use its `Load()`, `IsLoaded` and `Show()`. The service tracks a separate ad.

Create one `LevelBreak` when a level starts. Call `EndLevel(ContinueGame)` on the UI thread at the break, with your own method to start the next level. Configure a default interstitial unit first or set `AdConfig.UseTestAdUnitIds = true` in your test app.

```csharp
using System;
using System.Diagnostics;
using Plugin.AdMob;
using Plugin.AdMob.Services;

public sealed class LevelBreak
{
    private readonly IInterstitialAd ad;
    private bool used;

    public LevelBreak(IInterstitialAdService service)
    {
        ad = service.CreateAd();
        ad.OnAdFailedToLoad += (_, error) => Debug.WriteLine(error.Message);
        ad.Load();
    }

    public void EndLevel(Action continueGame)
    {
        if (used) return;
        used = true;
        if (!ad.IsLoaded)
        {
            continueGame();
            return;
        }

        bool finished = false;
        void Finish(object? sender, EventArgs args)
        {
            if (finished) return;
            finished = true;
            ad.OnAdDismissed -= Finish;
            ad.OnAdFailedToShow -= Failed;
            continueGame();
        }

        void Failed(object? sender, IAdError error)
        {
            Debug.WriteLine(error.Message);
            Finish(null, EventArgs.Empty);
        }

        ad.OnAdDismissed += Finish;
        ad.OnAdFailedToShow += Failed;
        try { ad.Show(); }
        catch (Exception error) when (!finished)
        {
            Debug.WriteLine(error.Message);
            Finish(null, EventArgs.Empty);
        }
    }
}
```

- **Still loading, failed to load or expired.** Skip that break. Showing from `OnAdLoaded` could interrupt the next level. A request can wait for [consent](Consent.md).
- **Showing.** `OnAdShowed`, clicks and impressions do not end the break. Keep the instance alive until dismissal or a reported show failure. Use the captured ad in callbacks because the event sender can be a native SDK object on iOS.
- **Rewarded formats.** Use the same events on the returned rewarded ad. Grant a reward only from `OnUserEarnedReward`. Dismissal alone says nothing about eligibility.

Show only from an active screen with no other full-screen ad open. The catch handles a synchronous `Show()` exception separately from an SDK failure event. If the OS tears down the screen without a callback, restore your game from its own saved state.

## Interface

```
public interface IInterstitialAdService
{
    
    bool IsAdLoaded { get; }

    IInterstitialAd CreateAd(string? adUnitId = null);

    void PrepareAd(string? adUnitId = null);

    void ShowAd();

    event EventHandler OnAdLoaded;

    event EventHandler<IAdError> OnAdFailedToLoad;
}
```

| Property | Description |
| --- | --- |
| `IsAdLoaded` | True when an ad is ready to be presented to the user. Turns false once the ad is shown or expires (1 hour after loading). |

| Event | Description |
| --- | --- |
| `OnAdLoaded` | Raised when an ad is loaded, after calling PrepareAd. You can now call ShowAd to present the ad to the user. Note: This is not a catch-all event handler. When using CreateAd, you should register to the ad loaded event handler of the IInterstitialAd returned by the method. |
| `OnAdFailedToLoad` | Raised when the ad requested by PrepareAd fails to load, with the reason in `IAdError.Message`. Like `OnAdLoaded`, it isn't raised for ads created with CreateAd: subscribe to the `OnAdFailedToLoad` event of the IInterstitialAd returned by the method. |

| Method | Description |
| --- | --- |
| `PrepareAd` | Preloads an interstitial ad using the provided `adUnitId`. If no `adUnitId` is provided, it will use configured default -  `AdConfig.DefaultInterstitialAdUnitId`. If consent doesn't allow ad requests yet, the ad loads as soon as it does. |
| `ShowAd` | Displays the interstitial ad which was prepared when `PrepareAd` was called. If no ad was prepared, nothing will be shown. |
| `CreateAd` | Creates an interstitial ad instance which you can use to preload and show later on. This enables you to preload multiple interstitial ads at the same time, using different ad unit IDs. If no `adUnitId` is provided, it will use configured default -  `AdConfig.DefaultInterstitialAdUnitId`. Calling `Load()` on it before consent allows ad requests waits and requests the ad once consent allows it. |

## Ad instance API (`IInterstitialAd`)

If you need full control (including per-ad event handling), use `CreateAd(...)` and subscribe to the returned `IInterstitialAd` events:

```
public interface IInterstitialAd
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

> [!TIP]
> If calling `ShowAd()` (or `Show()`) sometimes does nothing, make sure you only show the ad after it has loaded (use `IsAdLoaded` / `IsLoaded` and/or the `OnAdLoaded` event).
