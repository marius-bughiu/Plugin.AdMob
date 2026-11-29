Check out the [samples](https://github.com/marius-bughiu/Plugin.AdMob/tree/main/samples) folder for fully functional plugin integration examples.

## Ad Inspector

In `Foo.Bar.SampleApp` on Android or iOS, complete the consent flow and tap **Open Ad Inspector** to inspect ad requests and mediation adapters. Emulators and simulators are test devices automatically. To use a physical device, register it with `AdConfig.AddTestDevice("<device-id>")` in `MauiProgram.cs` (see [Test devices](Configuration.md#test-devices)). The SDK prints the device ID to the device log when the app first requests an ad.

| Type | iOS | Android |
|---|---|---|
| Banner | ![Simulator Screenshot - iPhone 15 - 2024-04-06 at 19 08 41](https://github.com/marius-bughiu/Plugin.AdMob/assets/11870708/3ae7f1e2-fefb-4f83-aa2d-7a0bcea2a2a5) | ![Screenshot_1712419847](https://github.com/marius-bughiu/Plugin.AdMob/assets/11870708/3dd097d0-dc5e-484e-93be-078edbfc6134) |
| Interstitial | ![Simulator Screenshot - iPhone 15 - 2024-04-06 at 19 08 48](https://github.com/marius-bughiu/Plugin.AdMob/assets/11870708/107cdaa1-b52b-461b-98a3-222ff2451a9b) | ![Screenshot_1712419852](https://github.com/marius-bughiu/Plugin.AdMob/assets/11870708/84f7f44e-1aad-4a45-81e2-efef702317d3) |
