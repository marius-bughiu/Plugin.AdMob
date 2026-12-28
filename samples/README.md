# .NET MAUI test banner samples

Choose the snapshot for the `Plugin.AdMob` version installed in your app. The sample on `main` may target a different .NET version.

| Sample snapshot | Android and iOS project | Test setup | Fixed-size banner |
| --- | --- | --- | --- |
| [Plugin.AdMob 10.0.130](https://github.com/marius-bughiu/Plugin.AdMob/tree/v10.0.130.0/samples/Foo.Bar.SampleApp) | [.NET 10](https://github.com/marius-bughiu/Plugin.AdMob/blob/v10.0.130.0/samples/Foo.Bar.SampleApp/Foo.Bar.SampleApp.csproj#L4) | [MauiProgram.cs](https://github.com/marius-bughiu/Plugin.AdMob/blob/v10.0.130.0/samples/Foo.Bar.SampleApp/MauiProgram.cs#L11-L17) | [MainPage.xaml](https://github.com/marius-bughiu/Plugin.AdMob/blob/v10.0.130.0/samples/Foo.Bar.SampleApp/MainPage.xaml#L198) |
| [Plugin.AdMob 11.0.0](https://github.com/marius-bughiu/Plugin.AdMob/tree/v11.0.0.0/samples/Foo.Bar.SampleApp) | [.NET 11](https://github.com/marius-bughiu/Plugin.AdMob/blob/v11.0.0.0/samples/Foo.Bar.SampleApp/Foo.Bar.SampleApp.csproj#L4) | [MauiProgram.cs](https://github.com/marius-bughiu/Plugin.AdMob/blob/v11.0.0.0/samples/Foo.Bar.SampleApp/MauiProgram.cs#L11-L17) | [MainPage.xaml](https://github.com/marius-bughiu/Plugin.AdMob/blob/v11.0.0.0/samples/Foo.Bar.SampleApp/MainPage.xaml#L198) |

For another version, open its NuGet page and follow the GitHub link under **Release Notes**, if available. Select the release tag and look for `samples/Foo.Bar.SampleApp`.

## Compare your banner

1. In `MauiProgram.cs`, the sample enables test ads with `AdConfig.UseTestAdUnitIds = true` before registering the plugin with `UseAdMob()`.
2. In `MainPage.xaml`, find the fixed-size banner `<admob:BannerAd AdSize="Banner" />`. Keep test ads enabled and leave `AdUnitId` unset for this comparison.

Keep your app’s NuGet `PackageReference` to `Plugin.AdMob`. Leave the relative `ProjectReference` in the sample. It builds the plugin from source at `../../src/Plugin.AdMob/Plugin.AdMob.csproj` and depends on this repository’s folder layout.
