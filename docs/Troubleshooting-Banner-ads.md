## Troubleshooting (Banner ads)

## Banner sometimes doesn’t appear and you don’t know if it loaded

Start with the [C# test page](Banner-ads.md#a-test-banner-in-c). Check the banner
after the page appears on Android or iOS. Windows and Mac Catalyst do not show ads.

| What you observe | What to check |
|---|---|
| `IsLoaded` is false right after construction | This is the initial state. Subscribe to `OnAdLoaded` and `OnAdFailedToLoad` before adding the banner to the layout. |
| `banner.Parent` or `banner.Handler` is still null on the displayed page | Check that the same banner instance belongs to the visible layout, the page is displayed and [`UseAdMob()` is registered](Setup.md). |
| The handler exists but neither event fires | Check the platform app ID, [consent](Consent.md) and [SDK initialization](Setup.md#initialization). An empty slot alone cannot tell you whether a request was sent. |
| `OnAdFailedToLoad` fires | Inspect `error.Message` in the callback with the debugger. See [Ads not showing](Troubleshooting-Ads-not-showing.md) for request failures. |
| `OnAdLoaded` fires but the slot is blank | Check the row height, clipping and parent visibility. Keep the banner in the layout during [adaptive size changes](Banner-ads.md#adaptive-banners). |

Use the load events for a status label or placeholder. Binding the banner's own
`IsVisible` to `IsLoaded` can leave it hidden after a failed reload. A hidden adaptive
banner can miss the next width change.

### Related issues

- [`#64`](https://github.com/marius-bughiu/Plugin.AdMob/issues/64) (events existed but were not documented; `IsLoaded` added for easier UX)
- [Loading a banner in C#](https://github.com/marius-bughiu/Plugin.AdMob/discussions/44)
- [Diagnosing intermittent banners](https://github.com/marius-bughiu/Plugin.AdMob/discussions/65)

## Crash on iOS when specifying banner size

### Symptoms

- Setting `AdSize="LargeBanner"` (or other sizes) causes an exception on iOS.

### Fix / mitigation

- Update to the latest plugin version (this was fixed historically; see closed issue #4).

### Related issues

- [`#4`](https://github.com/marius-bughiu/Plugin.AdMob/issues/4) (iOS crash when specifying banner sizes)
