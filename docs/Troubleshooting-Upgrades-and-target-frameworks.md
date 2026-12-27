## Troubleshooting (Upgrades & target frameworks)

For what to change when you update the plugin, for example 10.0.120.3's Android API 24 minimum, `Xamarin.AndroidX.Fragment.Ktx` 1.9.1 requirement and legacy SDK conflicts, see [Upgrading](Upgrading.md).

## “Package is not compatible with netX.Y-windows...”

NuGet can reject a package that has no assembly for your target. You can also see `CS0246` for `Plugin.AdMob` or `BannerAd` after a successful restore if a project condition excluded the package from that build.

### Keep the reference available to shared code

Check the target frameworks in your app’s `.csproj` and the version NuGet resolved. These published versions include Windows and Mac Catalyst assemblies alongside Android and iOS.

| MAUI app | Plugin.AdMob | Minimum Microsoft.Maui.Controls |
| --- | --- | --- |
| .NET 11 | [11.0.0](https://www.nuget.org/packages/Plugin.AdMob/11.0.0) | 11.0.0 |
| .NET 10 | [10.0.130](https://www.nuget.org/packages/Plugin.AdMob/10.0.130) | 10.0.130 |

Both packages target Windows SDK 10.0.19041. The Mac Catalyst targets are 27.2 for .NET 11 and 26.0 for .NET 10. These are [compile-time platform versions](https://learn.microsoft.com/en-us/dotnet/standard/frameworks#os-version-in-tfms), separate from the minimum OS your app supports.

For matching targets, keep a single reference outside platform conditions. Here’s the .NET 11 example.

```xml
<ItemGroup>
  <PackageReference Include="Plugin.AdMob" Version="11.0.0" />
</ItemGroup>
```

This lets shared `builder.UseAdMob()` calls and `BannerAd` markup compile on desktop. [Ads display only on Android and iOS](Setup.md#platform-support).

Run `dotnet restore`, then build the affected target again. In `obj/project.assets.json`, look under `targets` for that framework and check that the `Plugin.AdMob/<version>` entry has a `compile` asset ending in `Plugin.AdMob.dll`. The package name alone can appear even when there’s no DLL for that target.

### Older packages without desktop assemblies

[Issue #26](https://github.com/marius-bughiu/Plugin.AdMob/issues/26) involved 1.3.1-beta.7, which had only Android and iOS assemblies. If you must stay on a mobile-only package, move its existing reference into the following group.

```xml
<ItemGroup Condition="$([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'android' Or $([MSBuild]::GetTargetPlatformIdentifier('$(TargetFramework)')) == 'ios'">
  <!-- Move your existing Plugin.AdMob PackageReference here. -->
</ItemGroup>
```

Keep all plugin imports, registrations and controls, including XAML, out of desktop builds too.

The [platform identifier](https://learn.microsoft.com/en-us/visualstudio/msbuild/property-functions) also matches versioned targets such as `net11.0-android37.0` and `net11.0-ios27.2`. Exact comparisons with `net11.0-android` and `net11.0-ios` skip those targets, even in platform settings such as `SupportedOSPlatformVersion`.
