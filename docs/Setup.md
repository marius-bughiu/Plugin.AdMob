## First test ad

Start in a new .NET 11 MAUI app (`dotnet new maui`) with the mobile workloads installed. Use an Android emulator or iOS simulator. You only need to edit the platform file for the target you want to try.

### Install and register the plugin

**.NET 11** — Run this command in the app directory.

```sh
dotnet add package Plugin.AdMob --version 11.0.0
```

**.NET 10** — Follow the full [Android](#android-setup) or [iOS](#ios-setup) checklist as well as the shared code below. Use Microsoft.Maui.Controls `10.0.130` or later in the 10.0 line. If the template's `$(MauiVersion)` is older, update the Controls package reference before running `dotnet add package Plugin.AdMob --version 10.0.130`. Skip the .NET 11 command above.

For either version, add these imports at the top of `MauiProgram.cs`.

```csharp
using Plugin.AdMob;
using Plugin.AdMob.Configuration;
```

In `CreateMauiApp()`, add these two lines before `return builder.Build();`.

```csharp
AdConfig.UseTestAdUnitIds = true;
builder.UseAdMob();
```

The test switch supplies Google's **ad unit ID** for the banner. You still need an **app ID** in the platform file. App IDs contain `~`. Ad unit IDs contain `/`.

### Add the sample app ID

**Android.** In `Platforms/Android/AndroidManifest.xml`, put this [sample app ID](https://developers.google.com/admob/android/next-gen/quick-start) inside the existing `<application>` element.

```xml
<meta-data android:name="com.google.android.gms.ads.APPLICATION_ID"
           android:value="ca-app-pub-3940256099942544~3347511713" />
```

**iOS.** In `Platforms/iOS/Info.plist`, put this [sample app ID](https://developers.google.com/admob/ios/quick-start) inside the top-level `<dict>`.

```xml
<key>GADApplicationIdentifier</key>
<string>ca-app-pub-3940256099942544~1458002511</string>
```

If the key already exists, keep just one entry. The stock .NET 11 template already includes Android's network permissions and sets the minimums to Android 24 and iOS 15.

### Show a banner

Add this attribute to the opening `ContentPage` tag in `MainPage.xaml`.

```xml
xmlns:admob="clr-namespace:Plugin.AdMob;assembly=Plugin.AdMob"
```

Wrap the template's `ScrollView` in a grid. Keep its original contents, including the counter button, and add `Grid.Row="1"` to the `ScrollView`. The banner gets its own full-width row.

```xml
<Grid RowDefinitions="Auto,*">
    <admob:BannerAd />
    <ScrollView Grid.Row="1">
        <!-- Keep the existing VerticalStackLayout and its children here. -->
    </ScrollView>
</Grid>
```

Rebuild and launch the app. If a consent form appears, complete it. The plugin waits until Google's User Messaging Platform (UMP) allows ad requests. Look for a test banner above the page content. If the area stays blank or the app exits, [check the app ID, consent and banner events](Troubleshooting-Ads-not-showing.md#first-banner-stays-empty).

## Before you publish

- Replace each sample app ID with your own app ID for that platform. Configure your own [ad unit IDs](Configuration.md#default-ad-unit-ids) and remove the test override from production builds.
- Configure and publish the applicable [consent messages](Consent.md) for your app in AdMob. Remove any test-only consent settings.
- Check the [Android](#android-setup) and [iOS](#ios-setup) settings for each platform you ship. The iOS checklist includes attribution, tracking permission if requested, and the existing device-build settings.

## Initialization

Register `builder.UseAdMob();` once in `MauiProgram.cs`. If you followed the first test above, this is already done.

With the default consent flow, the plugin starts the Google Mobile Ads SDK when UMP allows ad requests. Stored consent from a previous session can allow requests as soon as the session's consent update starts. Ads requested during SDK startup wait until it completes. You don't need to initialize the native SDK manually.

To check startup, import `Plugin.AdMob.Services` and use this inside an async method after the Android or iOS page appears. A timeout ends only the diagnostic wait. The SDK may still be starting.

```csharp
if (IPlatformApplication.Current is not { } platform)
    return;

var ads = platform.Services.GetRequiredService<IMobileAdsService>();
try
{
    var status = await ads.Initialization.WaitAsync(TimeSpan.FromSeconds(60));
    foreach (var adapter in status.AdapterStatuses)
    {
        Console.WriteLine($"{adapter.Name}: {adapter.State} in {adapter.Latency.TotalMilliseconds} ms. {adapter.Description}");
    }
}
catch (TimeoutException)
{
    Console.WriteLine("Initialization pending. Check consent and the platform app ID.");
}
```

The list includes the Google Mobile Ads SDK itself (`com.google.android.libraries.ads.mobile.sdk.MobileAds` on Android, `GADMobileAds` on iOS) and the adapters the SDK looks for. An adapter that initialized is `Ready`; one that failed, timed out or isn't in your app is `NotReady`, and `Description` is the SDK's explanation (on iOS it also repeats the state). `Initialization` completes only after the plugin has started the SDK, which waits for consent, and never on MacCatalyst or Windows, so give it a timeout if your code waits for it, for example `Initialization.WaitAsync(TimeSpan.FromSeconds(60))`. The first start on a newly created iOS simulator can take close to a minute.

## Platform support

- **Android / iOS**: fully supported.
- **MacCatalyst / Windows**: the plugin registers handlers so your app can compile and run cross-platform, but ads are not displayed on these platforms.

## Android setup

In `Platforms/Android/AndroidManifest.xml`, check that the [app ID](#add-the-sample-app-id) appears once inside `<application>`. Use your own app ID for publication. Add any missing permissions directly under `<manifest>`.

```xml
<uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" />
<uses-permission android:name="android.permission.INTERNET" />
```

The Google Mobile Ads SDK declares the activity it shows full-screen ads in, so your manifest doesn't need one. If your manifest has a `com.google.android.gms.ads.AdActivity` entry from an earlier setup, remove it because the Next-Gen SDK doesn't have that class.

Check that the minimum supported Android version is **24** or higher in your app's `.csproj` (23 is enough on Plugin.AdMob 10.0.120.2 and earlier) — the Google Mobile Ads Next-Gen SDK depends on `androidx.webkit`, which requires API 24, and lower values cause manifest merger errors (see [Troubleshooting-Android](Troubleshooting-Android.md#androidmanifest-namespace-warnings-on-net-10--api-35)). Edit the existing Android setting if present. For .NET 10 use `net10.0-android` in place of `net11.0-android` below.

```
<PropertyGroup Condition="'$(TargetFramework)' == 'net11.0-android'">
	<SupportedOSPlatformVersion>24.0</SupportedOSPlatformVersion>
</PropertyGroup>
```

See Google’s [GMA Next-Gen SDK guide](https://developers.google.com/admob/android/next-gen/quick-start) for more details.

For a fully working example, check out the [samples folder](https://github.com/marius-bughiu/Plugin.AdMob/tree/main/samples).

## iOS setup

1. In `Platforms/iOS/Info.plist`, check `GADApplicationIdentifier` and add the current `SKAdNetworkItems` list from [Get started with AdMob on iOS](https://developers.google.com/admob/ios/quick-start).

2. For device builds and .NET 10, keep the existing compatibility setting in `Platforms/iOS/Info.plist` while device validation is pending. It cannot replace `GADApplicationIdentifier`.

```xml
<key>GADIsAdManagerApp</key>
<true/>
```

Only if your app asks for App Tracking Transparency (ATT) permission, including through an AdMob IDFA message, add `NSUserTrackingUsageDescription` with a clear explanation specific to your app.

```xml
<key>NSUserTrackingUsageDescription</key>
<string>This identifier will be used to deliver personalized ads to you.</string>
```

See [Consent](Consent.md#ios-ump-idfa-and-att) for the recommended UMP and ATT message flow. When using an AdMob IDFA message, let UMP present the explainer and native ATT prompt; don't request ATT separately in app code.

> [!NOTE]
> Google also recommends adding [App Transport Security exceptions](https://developers.google.com/admob/ios/app-transport-security) to your `Info.plist`, as production ad creatives may serve media over non-HTTPS connections.

3. Enable Swift library linking by adding the following to your app's `.csproj`. This is only needed starting from version 2.0.0 of the plugin.

```
<Target Name="LinkWithSwift" DependsOnTargets="_ParseBundlerArguments;_DetectSdkLocations" BeforeTargets="_LinkNativeExecutable">
    <PropertyGroup>
        <_SwiftPlatform Condition="$(RuntimeIdentifier.StartsWith('iossimulator-'))">iphonesimulator</_SwiftPlatform>
        <_SwiftPlatform Condition="$(RuntimeIdentifier.StartsWith('ios-'))">iphoneos</_SwiftPlatform>
    </PropertyGroup>
    <ItemGroup>
        <_CustomLinkFlags Include="-L" />
        <_CustomLinkFlags Include="/usr/lib/swift" />
        <_CustomLinkFlags Include="-L" />
        <_CustomLinkFlags Include="$(_SdkDevPath)/Toolchains/XcodeDefault.xctoolchain/usr/lib/swift/$(_SwiftPlatform)" />
        <_CustomLinkFlags Include="-Wl,-rpath" />
        <_CustomLinkFlags Include="-Wl,/usr/lib/swift" />
    </ItemGroup>
</Target>
```

4. Check that the iOS `SupportedOSPlatformVersion` in your app’s `.csproj` is at least **15.0**. Set it explicitly for the `Jc.UMP.iOS` build targets. For .NET 10 use `net10.0-ios` below.

```
<PropertyGroup Condition="'$(TargetFramework)' == 'net11.0-ios'">
	<SupportedOSPlatformVersion>15.0</SupportedOSPlatformVersion>
</PropertyGroup>
```

For device builds and .NET 10, keep the matching key in `Platforms/iOS/Info.plist` as well.

```
<key>MinimumOSVersion</key>
<string>15.0</string>
```

For a fully working example, check out the [samples folder](https://github.com/marius-bughiu/Plugin.AdMob/tree/main/samples).
