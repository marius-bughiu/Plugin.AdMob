## Displaying a native ad

Add the controls namespace at the top of your page:

```
xmlns:admob="clr-namespace:Plugin.AdMob;assembly=Plugin.AdMob"
```

Place the ad view on your page and supply `AdContent` that meets the [AdMob policies for native ads](https://support.google.com/admob/answer/6329638).

On Android and iOS, the plugin sets the binding context of `AdContent` to the loaded `INativeAd`. Set `x:DataType="admob:INativeAd"` on the inner `ContentView` so MAUI compiles the ad bindings against that type. Keep the page or feed item's own `x:DataType` on its surrounding layout.

```
<admob:NativeAdView AdUnitId="ca-app-pub-xxxxxxxxxxxxxxxx/xxxxxxxxxx">
    <admob:NativeAdView.AdContent>
        <ContentView x:DataType="admob:INativeAd">
            <VerticalStackLayout>
                <Image Source="{Binding ImageUri}" />
                <Label Text="{Binding Headline}" FontAttributes="Bold" FontSize="18" />
                <Label Text="{Binding Body}" TextColor="Purple" />
            </VerticalStackLayout>
        </ContentView>
    </admob:NativeAdView.AdContent>
</admob:NativeAdView>
```

> [!NOTE]
> The `AdUnitId` is optional when using test ads. You can enable test ads by setting `AdConfig.UseTestAdUnitIds` to `true`.

## Displaying media content (video ads)

To display a native ad's media content (a video, or the main image when the ad has no video), place a `MediaView` inside your `AdContent`. The Google Mobile Ads SDK renders the media into it and manages playback automatically:

```
<admob:NativeAdView>
    <admob:NativeAdView.AdContent>
        <ContentView x:DataType="admob:INativeAd">
            <VerticalStackLayout>
                <admob:MediaView HeightRequest="200" />
                <Label Text="{Binding Headline}" FontAttributes="Bold" FontSize="18" />
                <Label Text="{Binding Body}" />
            </VerticalStackLayout>
        </ContentView>
    </admob:NativeAdView.AdContent>
</admob:NativeAdView>
```

Video playback can be configured by passing `VideoOptions` when creating the ad through the service:

```
var nativeAd = _nativeAdService.CreateAd(
    "ca-app-pub-xxxxxxxxxxxxxxxx/xxxxxxxxxx",
    new VideoOptions
    {
        StartMuted = true,
        CustomControlsRequested = false,
        ClickToExpandRequested = false,
    });
```

After the ad loads, `INativeAd` exposes the media details (`HasVideoContent`, `VideoAspectRatio`, `VideoDuration`, `VideoCurrentTime`) and raises the video lifecycle events (`OnVideoStart`, `OnVideoPlay`, `OnVideoPause`, `OnVideoEnd`, `OnVideoMuted`). Use `VideoAspectRatio` to size the `MediaView` to match the creative.

> [!NOTE]
> During development, enable `AdConfig.UseTestAdUnitIds` and pass `VideoOptions` to `CreateAd` — the request is then routed to Google's platform-specific native **video** demo ad unit automatically. An explicitly specified ad unit ID always wins over `AdConfig.UseTestAdUnitIds`.

> [!NOTE]
> Some creatives report `VideoDuration` as zero at load time; the value becomes accurate once playback starts.

## Custom video controls

By default the Google Mobile Ads SDK renders its own play/pause/mute overlay on the video. If you want to drive playback from your own UI instead, request custom controls and use the playback methods on `INativeAd`:

```
var nativeAd = _nativeAdService.CreateAd(
    adUnitId,
    new VideoOptions { StartMuted = true, CustomControlsRequested = true });

nativeAd.OnAdLoaded += (_, _) =>
{
    if (nativeAd.VideoCustomControlsEnabled)
    {
        // Your own buttons can now drive playback:
        nativeAd.PlayVideo();
        nativeAd.PauseVideo();
        nativeAd.SetVideoMuted(true);
    }
};
```

`PlayVideo()`, `PauseVideo()` and `SetVideoMuted(bool)` are no-ops unless `VideoCustomControlsEnabled` is `true`. Custom controls are only ever enabled when **both** your request opted in (`CustomControlsRequested = true`) **and** the served ad allows them — so always gate your controls on `VideoCustomControlsEnabled` after the ad loads, and keep a fallback for when it is `false`.

> [!IMPORTANT]
> Custom video controls require ad inventory that enables them. **AdMob does not** — neither its production inventory nor its native video demo ad unit grants custom controls, so `VideoCustomControlsEnabled` will be `false` and the SDK's built-in overlay controls are shown. Custom controls are an **Google Ad Manager** feature. See [Troubleshooting-Native-ads](Troubleshooting-Native-ads.md#custom-video-controls-are-never-enabled-videocustomcontrolsenabled-is-always-false).

## Native ad model (`INativeAd`)

The binding context for `NativeAdView.AdContent` is an `INativeAd` instance. Some assets are required by policy (for example `Headline` and `Body`) and some are optional, and may be `null`.

```
public interface INativeAd
{
    string AdUnitId { get; }
    bool IsLoaded { get; }

    string? Advertiser { get; }
    string? Body { get; }
    string? CallToAction { get; }
    string? Headline { get; }
    string? IconUri { get; }
    string? ImageUri { get; }
    string? Price { get; }
    double? StarRating { get; }
    string? Store { get; }

    VideoOptions? VideoOptions { get; }
    bool HasVideoContent { get; }
    double VideoAspectRatio { get; }
    TimeSpan VideoDuration { get; }
    TimeSpan VideoCurrentTime { get; }
    bool IsVideoMuted { get; }
    bool VideoCustomControlsEnabled { get; }
    bool VideoClickToExpandEnabled { get; }

    void PlayVideo();
    void PauseVideo();
    void SetVideoMuted(bool muted);

    event EventHandler OnAdLoaded;
    event EventHandler<IAdError> OnAdFailedToLoad;
    event EventHandler? OnAdImpression;
    event EventHandler? OnAdClicked;
    event EventHandler? OnAdSwiped;
    event EventHandler? OnAdOpened;
    event EventHandler? OnAdClosed;
    event EventHandler? OnVideoStart;
    event EventHandler? OnVideoPlay;
    event EventHandler? OnVideoPause;
    event EventHandler? OnVideoEnd;
    event EventHandler<bool>? OnVideoMuted;

    void Load();
}
```

> [!NOTE]
> `OnVideoStart` is supported only by Android. On iOS the first `OnVideoPlay` marks the beginning of playback.

> [!NOTE]
> `VideoClickToExpandEnabled` reports the loaded ad's actual state on iOS, but on Android it reports what was
> requested through `VideoOptions.ClickToExpandRequested` — it is `false` when the ad was created without video
> options. The Google Mobile Ads Next-Gen SDK no longer exposes the effective state on its video controller.
> Requesting the behavior still works on both platforms.

### Advanced usage

For more advanced scenarios, you can prepare as many `INativeAd` instances as needed and display them using the `NativeAdView`:

```
var nativeAd = _nativeAdService.CreateAd("ca-app-pub-xxxxxxxxxxxxxxxx/xxxxxxxxxx");
nativeAd.OnAdLoaded += (_, _) =>
{
    var customAdView = new MyCustomAdTemplate();
    var nativeAdView = new NativeAdView(nativeAd, customAdView);
    this.LayoutRoot.Add(nativeAdView);
};

nativeAd.Load();
```

`Load()` only requests an ad once consent allows it (`IAdConsentService.CanRequestAds()`, unless you disabled the consent check). Called earlier, it waits for consent and requests the ad then.

If sending the ad request throws, for example inside the Google Mobile Ads SDK, `Load()` doesn't throw: it raises `OnAdFailedToLoad` with the exception's type and message in `IAdError.Message`. A `NativeAdView` forwards it through its own `OnAdFailedToLoad`.

To obtain the service:

```
var nativeAdService = IPlatformApplication.Current.Services.GetRequiredService<INativeAdService>();
```