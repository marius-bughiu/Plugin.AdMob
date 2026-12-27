## Enable R8 for Android Release

Add this after the target frameworks in your MAUI app's `.csproj`. Keep Release trimming enabled for .NET assemblies. R8 shrinks Java and Kotlin bytecode (DEX).

```xml
<PropertyGroup Condition="$(TargetFramework.Contains('-android')) and '$(Configuration)' == 'Release'">
  <AndroidLinkTool>r8</AndroidLinkTool>
  <AndroidR8ObfuscationMode>private-members</AndroidR8ObfuscationMode>
</PropertyGroup>
```

- **.NET 10** requires .NET for Android **36.1.118 or later**. Set both properties. R8's default mode here (`disabled`) still shrinks code but skips optimization and obfuscation.
- **.NET 11** still needs `AndroidLinkTool` set to `r8`. You can omit the second property if you haven't overridden the `private-members` default.

[Private-member mode](https://learn.microsoft.com/en-us/dotnet/maui/android/deployment/google-play-requirements?view=net-maui-10.0) enables optimization and lets R8 rename private and package-private members. It preserves Java class names and public and protected member names.

## Measure your bundle

From the app directory, check the .NET for Android version and look for `r8` and `private-members`. Substitute `net10.0-android` for .NET 10.

```sh
dotnet msbuild -p:TargetFramework=net11.0-android -p:Configuration=Release \
  -getProperty:XamarinAndroidVersion,AndroidLinkTool,AndroidR8ObfuscationMode
```

Add `-p:AndroidPackageFormats=aab` to your Android Release build. Run the [Android CLI](https://developer.android.com/tools/agents/android-cli/commands/analyze) on the app bundle (AAB) under `bin/Release`.

```sh
android analyze path/to/app.aab
```

Check **uncompressed DEX size** and the shrinking, optimization and obfuscation scores. [Google Play's preview](https://support.google.com/googleplay/android-developer/answer/18852573) lists **25% per applicable metric** from **15 February 2027** for apps over **10 MB** of DEX and games over **50 MB**. Verify your version in Play Console's App bundle explorer. Local scores can't establish compliance.

Without `analyze`, open the AAB as a ZIP. Sum the uncompressed sizes of `*/dex/*.dex`. In `BUNDLE-METADATA/com.android.tools/r8.json`, look under `stats`. Subtract `noShrinkingPercentage`, `noOptimizationPercentage` and `noObfuscationPercentage` individually from 100 to estimate coverage. Missing scores aren't zero. [Android vitals](https://developer.android.com/google/play/vitals/code-optimization) can estimate obfuscation without usable metadata.

## Example results

[Measurements from 26 December 2026](https://github.com/marius-bughiu/Plugin.AdMob/issues/165) used a new .NET 11 MAUI app (Release, arm64). The ad builds included one Plugin.AdMob 11.0.0 banner. Both R8 builds used `private-members`.

| Metric | R8, no plugin | R8 + ad | Ad, no R8 |
| --- | ---: | ---: | ---: |
| DEX | 5.2 MB | 10.9 MB | 29.0 MB |
| Shrinking | 65% | 77% | — |
| Optimization | 62% | 71% | — |
| Obfuscation | 28% | 21% | — |

A separate unsigned banner build on 27 December 2026 (.NET 11 CoreCLR, .NET for Android 37.2.31, R8 9.5.26) contained 10,875,236 DEX bytes. Its `noObfuscationPercentage` was 78.78, giving **21.22%** local coverage. Android CLI 1.0.16261425 lacked `analyze`, so that comparison remains open.

**Low obfuscation?** Check for a `disabled` override and narrow overly broad keep rules in your app. Preserve rules for bindings and reflection, including the plugin's [native ad loader rule](https://github.com/marius-bughiu/Plugin.AdMob/pull/136). Rebuild, remeasure and exercise each format with test ads in Release. No plugin setting is known to raise this example to 25%.
