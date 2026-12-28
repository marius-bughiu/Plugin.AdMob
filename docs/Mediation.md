# AdMob mediation with Meta Audience Network

Keep requesting the **same AdMob ad unit ID** from your [banner](Banner-ads.md) or [interstitial](Interstitial-ads.md). AdMob chooses the ad source using the unit's mediation group. Your app supplies the network SDK and its adapter. There's no per-request network selection or Meta registration call in `Plugin.AdMob`.

## What has been verified?

| Evidence | Android | iOS |
| --- | --- | --- |
| [Project checks in #110](https://github.com/marius-bughiu/Plugin.AdMob/issues/110#issuecomment-6556780886) and [follow-up in #54](https://github.com/marius-bughiu/Plugin.AdMob/issues/54#issuecomment-6557614908) | With `AdMaui.MetaAdapter.Android` 6.21.0, the sample built without duplicate classes. Google's Facebook adapter 6.21.0.0 resolved, the Audience Network SDK loaded and AdMob ads loaded after consent. | With `AdMaui.MetaAdapter.iOS` 6.21.0, the simulator build linked against Google Mobile Ads (GMA) 12.10.0 and UMP 2.7.5. |
| [Contributor report in #54](https://github.com/marius-bughiu/Plugin.AdMob/issues/54#issuecomment-8115929087), `Plugin.AdMob` 11.0.0 | Meta bidding impressions with native AARs for Google's Facebook adapter 6.22.0.1 and Audience Network SDK 6.22.0, using `AndroidLibrary`, `Bind="false"` and ProGuard rules. The contributor used no Android AdMaui package and didn't check Android adapter status. | Meta bidding impressions with `AdMaui.MetaAdapter.iOS` 6.21.0 and GMA 12.10.0. The native SDK reported `GADMediationAdapterFacebook` ready on every observed start. |

In a [breakdown by format](https://github.com/marius-bughiu/Plugin.AdMob/issues/54#issuecomment-8148558075), the contributor reported Meta bidding impressions for **banners and interstitials** on both Android and iOS with `Plugin.AdMob` 11.0.0. They used banners anchored to the bottom of the screen and 300×250 medium rectangles in scrolling lists. Rewarded traffic was too low to draw conclusions.

**The project still needs to verify Meta banner and interstitial test ads** on real Android and iOS devices in Release builds ([#110](https://github.com/marius-bughiu/Plugin.AdMob/issues/110)). A successful build, SDK startup or Google ad load alone can't establish Meta delivery.

## Add the adapter to your app

Follow [Setup](Setup.md) first. Use `builder.UseAdMob()` once. Keep the AdMob **app ID** (`~`) in Android's `com.google.android.gms.ads.APPLICATION_ID` or iOS's `GADApplicationIdentifier`. The plugin targets Android API 24+ and iOS 15+. Set up [test ads](#verify-delivery-with-test-ads-only) before loading any mapped unit, including banners that load at startup.

The example uses the adapters from the project checks. Both `Plugin.AdMob` 11.0.0 (.NET 11) and 10.0.130 (.NET 10) reference `Xamarin.Google.Android.Libraries.Ads.Mobile.Sdk` 1.5.0 on Android and `Jc.GMA.iOS` 12.10.0 with `Jc.UMP.iOS` 2.7.5 on iOS. Keep your existing plugin reference. Add these groups inside your app's `.csproj` for the platforms you target.

```xml
<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android'">
  <PackageReference Include="AdMaui.MetaAdapter.Android" Version="6.21.0" />
</ItemGroup>
<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">
  <PackageReference Include="AdMaui.MetaAdapter.iOS" Version="6.21.0" />
</ItemGroup>
```

These community [Android](https://www.nuget.org/packages/AdMaui.MetaAdapter.Android/6.21.0) and [iOS](https://www.nuget.org/packages/AdMaui.MetaAdapter.iOS/6.21.0) packages bundle the native adapter and Audience Network SDK without adding a second managed GMA binding. Don't combine the Android package with the contributor's AARs. Other networks need their own compatible adapters and SDKs.

## Map the placement and review privacy settings

Use Google's Meta guides for [Android Next-Gen](https://developers.google.com/admob/android/next-gen/mediation/meta) and [iOS](https://developers.google.com/admob/ios/mediation/meta). Check the prerequisites and version history for the SDKs you actually resolve. The guides' current native dependency examples can be newer than the plugin's bindings.

1. In Meta, choose the app and platform, select Google AdMob as the mediation platform and create a placement for the format. Keep its **placement ID** for the mapping.
2. In AdMob **Mediation**, create or edit an enabled group for the platform, format and test location. Add the existing AdMob ad unit. Under **Bidding**, add **Meta Audience Network**, complete the partnership setup and map the unit to the Meta placement ID. Meta supports bidding only. Repeat for each platform and format. The app still uses the AdMob **ad unit ID** (`/`).
3. Check Meta's `app-ads.txt` instructions, Android media caching guidance and iOS `SKAdNetworkItems` in the guides above. In AdMob **Privacy & messaging**, include Meta in the applicable European and US state ad partner lists.

Keep the plugin's [consent flow](Consent.md). A positive `IAdConsentService.CanRequestAds()` result doesn't establish that every partner received the user's choices. Check Meta's Additional Consent and data processing requirements, including when choices change. Per-network privacy hooks are tracked in [#113](https://github.com/marius-bughiu/Plugin.AdMob/issues/113).

On iOS, respect the actual ATT decision. Avoid a second prompt when using UMP's IDFA message. For the bundled Audience Network 6.21.0 SDK, follow Meta's advertiser tracking guidance on iOS 15–16. On iOS 17+, the SDK reads the system ATT status and ignores the deprecated setter (see `FBAdSettings.h` in the iOS package).

## Check registration and initialization

For a Google-only test, set `AdConfig.UseTestAdUnitIds = true` in `MauiProgram.cs` before startup (`using Plugin.AdMob.Configuration;`). This substitutes Google's demo units for banners and interstitials. They **cannot exercise your mediation group**. With default consent handling you can inspect startup without loading an ad.

`UseAdMob()` registers `IMobileAdsService` from `Plugin.AdMob.Services`. Pass the injected service to this diagnostic method on Android or iOS. The plugin starts GMA when consent allows requests and queues loads during startup. Awaiting [Initialization](Setup.md#initialization) only observes that start. Don't start GMA a second time.

```csharp
static async Task CheckAdaptersAsync(IMobileAdsService mobileAds)
{
    try
    {
        var status = await mobileAds.Initialization.WaitAsync(TimeSpan.FromSeconds(60));
        if (status.AdapterStatuses.Count == 0)
            Console.WriteLine("The SDK reported no adapters.");

        foreach (var adapter in status.AdapterStatuses)
        {
            Console.WriteLine($"{adapter.Name} = {adapter.State} ({adapter.Latency.TotalMilliseconds:0} ms)");
        }
    }
    catch (TimeoutException)
    {
        Console.WriteLine("Timed out. Adapter state unknown.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Could not read adapter status ({ex.GetType().Name}).");
    }
}
```

Look for `com.google.ads.mediation.facebook.FacebookMediationAdapter` on Android or `GADMediationAdapterFacebook` on iOS. Names come from the SDK and can vary by version. The Google SDK's own entry is separate.

| Observation | What to check |
| --- | --- |
| Meta is `Ready` | The SDK reports the adapter initialized. It may still receive no bid or return no fill. |
| Meta is `NotReady` | Inspect `adapter.Description` locally. The SDK may have looked for a missing adapter, encountered an error or timed out initializing it. |
| The wait completed without a Meta entry | The SDK didn't report it. Check the app ID and group mapping, then verify registration in Ad Inspector. Absence alone doesn't prove the binary is missing. |
| The wait timed out or failed | Adapter state is unknown. Check consent, platform setup and SDK startup. The timeout only ends this wait. Windows and Mac Catalyst don't serve ads and the task never completes there. |

## Verify delivery with test ads only

Follow Google's test-ad instructions for [Android](https://developers.google.com/admob/android/next-gen/test-ads) and [iOS](https://developers.google.com/admob/ios/test-ads). **Stop before requesting a mapped unit if you can't confirm test mode for every source.** Mediated ads may lack a test label. Never click ads to verify delivery.

1. Register the real device as a test device in AdMob and configure an Ad Inspector gesture. Allow time for it to take effect. For programmatic test registration, call [`AdConfig.AddTestDevice(...)`](Configuration.md#test-devices) before initialization. Enable Meta test mode and test ads for every other eligible network separately. Google's Meta guides also require the Facebook app installed and signed in on the test device.
2. Only in that test setup, use the app's mapped unit with `AdConfig.UseTestAdUnitIds` off. After consent, make a test request and open Ad Inspector with the configured gesture. In **Adapters**, expand Meta and check the adapter and SDK versions and initialization status ([Android](https://developers.google.com/admob/android/next-gen/ad-inspector/verify-adapter-integrations), [iOS](https://developers.google.com/admob/ios/ad-inspector/verify-adapter-integrations)). If the adapter is missing, check the target-specific package references and whether the Release build retained the native class.
3. Enable **Single ad source test** for **Meta Audience Network (Bidding)**. Force restart to clear cached ads. Load a fresh banner and interstitial using their respective mapped units. Check each unit's SDK request log for Meta as the filling source and confirm its test creative displays. A generic `OnAdLoaded` can't identify the source. Turn off the single-source test and restart afterward. See [Android testing](https://developers.google.com/admob/android/next-gen/ad-inspector/test-ad-units) and [iOS testing](https://developers.google.com/admob/ios/ad-inspector/test-ad-units).
4. If there is no fill, check the selected source, placement format, targeting, test mode and request error. Record the platform, build, versions, format, adapter state and outcome separately. Keep IDs, account details and raw logs private. Leave delivery unverified until a Meta test ad displays.

## Upgrading and troubleshooting

- **Duplicate classes or XA4215 on Android.** Since 10.0.120.3, the plugin uses [Next-Gen](https://developers.google.com/admob/android/next-gen/migration), which includes the mediation interfaces. There is [no full-vs-Lite switch](https://github.com/marius-bughiu/Plugin.AdMob/issues/109). Keep one binding family. Remove legacy `Xamarin.GooglePlayServices.Ads` and `Xamarin.GooglePlayServices.Ads.Lite` references. [Anjo's Facebook adapter](https://www.nuget.org/packages/Anjo.Android.GoogleAds.Mediation.FacebookAdapter) pulls in `Anjo.Android.GoogleServices.Ads`, which also binds overlapping Java types. Use `dotnet nuget why MyApp.csproj Anjo.Android.GoogleServices.Ads` to find the parent package and replace it. Check target frameworks and transitive dependencies for other networks, especially older MonoAndroid-only bindings.
- **Missing status API.** `IMobileAdsService.Initialization` shipped in [10.0.130 and 11.0.0](https://github.com/marius-bughiu/Plugin.AdMob/issues/112). Match the plugin major to .NET and follow [Upgrading](Upgrading.md) for MAUI versions, platform conditions and Android type-name conflicts.
- **Missing iOS symbols.** The [GMA 13.1 / UMP 3.1 trial](https://github.com/marius-bughiu/Plugin.AdMob/pull/123#issuecomment-6556753005) with AdMaui 6.21.0 failed to link `GADLarge*AnchoredAdaptiveBannerAdSizeWithWidth`. Check for binding overrides and restore the matching set above. Recheck adapter compatibility and test the Release build when changing any SDK.
