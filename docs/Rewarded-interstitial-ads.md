Rewarded interstitial ads are displayed using the `IRewardedInterstitialAdService` service. The service is registered by the plugin and can be either injected or retrieved from the service provider as follows:

```
var rewardedInterstitialAdService = IPlatformApplication.Current.Services.GetRequiredService<IRewardedInterstitialAdService>();
```

Once you grab hold of the service instance, the next step is to preload the rewarded interstitial ad. You can do so by calling the `PrepareAd` method. You can pass your `adUnitId` as a parameter, or call it without any parameters to use the configured `AdConfig.DefaultRewardedInterstitialAdUnitId`. After the ad is prepared, simply call `ShowAd()` to display the rewarded interstitial ad.

### Interface

```
public interface IRewardedInterstitialAdService
{
    IRewardedInterstitialAd CreateAd(string? adUnitId = null);

    void PrepareAd(string? adUnitId = null, Action<RewardItem>? onUserEarnedReward = null);

    void ShowAd();

    bool IsAdLoaded { get; }

    event EventHandler OnAdLoaded;

    event EventHandler<IAdError> OnAdFailedToLoad;
}
```

| Property | Description |
| --- | --- |
| `IsAdLoaded` | True when an ad is ready to be presented to the user. Turns false once the ad is shown or expires (1 hour after loading). |

| Event | Description |
| --- | --- |
| `OnAdLoaded` | Raised when an ad is loaded, after calling PrepareAd. You can now call ShowAd to present the ad to the user. Note: This is not a catch-all event handler. When using CreateAd, you should register to the ad loaded event handler of the `IRewardedInterstitialAd` returned by the method. |
| `OnAdFailedToLoad` | Raised when the ad requested by PrepareAd fails to load, with the reason in `IAdError.Message`. Like `OnAdLoaded`, it isn't raised for ads created with CreateAd: subscribe to the `OnAdFailedToLoad` event of the `IRewardedInterstitialAd` returned by the method. |

| Method| Description |
| --- | --- |
| `PrepareAd` | Preloads a rewarded interstitial ad using the provided `adUnitId`. If no `adUnitId` is provided, it will use the configured default -  `AdConfig.DefaultRewardedInterstitialAdUnitId`. Use the `onUserEarnedReward` callback to get notified when the user earned his reward. If consent doesn't allow ad requests yet, the ad loads as soon as it does. |
| `ShowAd` | Displays the rewarded interstitial ad which was prepared when `PrepareAd` was called. If no ad was prepared, nothing will be shown. |
| `CreateAd` | Creates a rewarded interstitial ad instance which you can use to preload and show later on. This enables you to preload multiple rewarded interstitial ads at the same time, using different ad unit IDs. If no `adUnitId` is provided, it will use configured default -  `AdConfig.DefaultRewardedInterstitialAdUnitId`. Calling `Load()` on it before consent allows ad requests waits and requests the ad once consent allows it. |

## Ad instance API (`IRewardedInterstitialAd`)

For [dismissal and show failure](Interstitial-ads.md#continue-after-a-full-screen-ad), follow the same pattern with `IRewardedInterstitialAd`. Grant the reward only in `OnUserEarnedReward`, even if the ad closes first.

If you need full control (including per-ad event handling), use `CreateAd(...)` and subscribe to the returned `IRewardedInterstitialAd` events:

```
public interface IRewardedInterstitialAd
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
    event EventHandler<RewardItem> OnUserEarnedReward;

    void Load();
    void Show();
}
```

If sending the ad request throws, for example inside the Google Mobile Ads SDK, `Load()` doesn't throw: it raises `OnAdFailedToLoad` with the exception's type and message in `IAdError.Message`. `PrepareAd` reports it through the service's `OnAdFailedToLoad`.
