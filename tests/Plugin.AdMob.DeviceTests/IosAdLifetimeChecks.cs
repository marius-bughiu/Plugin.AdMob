#if IOS
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Plugin.AdMob.Services;

namespace Plugin.AdMob.DeviceTests;

internal static class IosAdLifetimeChecks
{
    private const int Trials = 3;
    private const int CollectionAttempts = 20;
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(15);

    public static async Task<bool> RunAsync(
        Layout bannerHost,
        IAppOpenAdService appOpen,
        IInterstitialAdService interstitial,
        IRewardedAdService rewarded,
        IRewardedInterstitialAdService rewardedInterstitial,
        INativeAdService native)
    {
        try
        {
            var samples = new List<Sample>();
            for (var trial = 0; trial < Trials; trial++)
            {
                samples.AddRange(await Task.WhenAll(
                    SampleAdAsync("app-open", appOpen.CreateAd(), ad => ad.Load(),
                        (ad, loaded, failed) => { ad.OnAdLoaded += loaded; ad.OnAdFailedToLoad += failed; },
                        (ad, loaded, failed) => { ad.OnAdLoaded -= loaded; ad.OnAdFailedToLoad -= failed; }),
                    SampleAdAsync("interstitial", interstitial.CreateAd(), ad => ad.Load(),
                        (ad, loaded, failed) => { ad.OnAdLoaded += loaded; ad.OnAdFailedToLoad += failed; },
                        (ad, loaded, failed) => { ad.OnAdLoaded -= loaded; ad.OnAdFailedToLoad -= failed; }),
                    SampleAdAsync("rewarded", rewarded.CreateAd(), ad => ad.Load(),
                        (ad, loaded, failed) => { ad.OnAdLoaded += loaded; ad.OnAdFailedToLoad += failed; },
                        (ad, loaded, failed) => { ad.OnAdLoaded -= loaded; ad.OnAdFailedToLoad -= failed; }),
                    SampleAdAsync("rewarded-interstitial", rewardedInterstitial.CreateAd(), ad => ad.Load(),
                        (ad, loaded, failed) => { ad.OnAdLoaded += loaded; ad.OnAdFailedToLoad += failed; },
                        (ad, loaded, failed) => { ad.OnAdLoaded -= loaded; ad.OnAdFailedToLoad -= failed; }),
                    SampleAdAsync("native", native.CreateAd(), ad => ad.Load(),
                        (ad, loaded, failed) => { ad.OnAdLoaded += loaded; ad.OnAdFailedToLoad += failed; },
                        (ad, loaded, failed) => { ad.OnAdLoaded -= loaded; ad.OnAdFailedToLoad -= failed; })));
            }

            samples.Add(await SampleBannerAsync(bannerHost));
            await CollectAsync(samples);

            var failedFormats = 0;
            var skippedFormats = 0;
            var formats = samples.GroupBy(sample => sample.Format).ToArray();
            foreach (var format in formats)
            {
                var alive = format.Sum(sample => sample.References.Count(reference => reference.IsAlive));
                var completed = format.Count(sample => sample.Completed);
                var status = alive > 0 ? "FAIL" : completed == 0 ? "SKIP" : "PASS";
                var details = string.Join(", ", format.Select(sample => sample.Detail).Distinct());
                HarnessLog.Line($"RESULT format=ios-lifetime-{format.Key} status={status} detail=\"completed {completed}/{format.Count()}; still alive {alive}; {details}\"");

                failedFormats += alive > 0 ? 1 : 0;
                skippedFormats += status == "SKIP" ? 1 : 0;
            }

            var overall = failedFormats > 0 ? "FAIL" : skippedFormats == formats.Length ? "SKIP" : "PASS";
            HarnessLog.Line($"RESULT format=ios-lifetime status={overall} detail=\"{failedFormats} failed, {skippedFormats} skipped\"");
            return failedFormats == 0;
        }
        catch (Exception ex)
        {
            var detail = ex.Message.Replace('\r', ' ').Replace('\n', ' ').Replace('"', '\'');
            HarnessLog.Line($"RESULT format=ios-lifetime status=FAIL detail=\"{detail}\"");
            return false;
        }
    }

    private static async Task<Sample> SampleAdAsync<TAd>(
        string format,
        TAd ad,
        Action<TAd> load,
        Action<TAd, EventHandler, EventHandler<IAdError>> subscribe,
        Action<TAd, EventHandler, EventHandler<IAdError>> unsubscribe) where TAd : class
    {
        var first = await AwaitLoadAsync(() => load(ad), (l, f) => subscribe(ad, l, f), (l, f) => unsubscribe(ad, l, f));
        if (first != LoadResult.Loaded)
        {
            return new Sample(format, [], false, $"initial load: {first}");
        }

        var second = await AwaitLoadAsync(() => load(ad), (l, f) => subscribe(ad, l, f), (l, f) => unsubscribe(ad, l, f));
        // A timed-out request can still be in flight and legitimately keep the wrapper alive.
        WeakReference[] references = second == LoadResult.TimedOut ? [] : [new WeakReference(ad)];
        return new Sample(format, references, second == LoadResult.Loaded, $"reload: {second}");
    }

    private static async Task<Sample> SampleBannerAsync(Layout host)
    {
        var banner = new BannerAd { AdSize = AdSize.Banner };

        try
        {
            var result = await AwaitLoadAsync(
                () => { host.Clear(); host.Add(banner); },
                (loaded, failed) => { banner.OnAdLoaded += loaded; banner.OnAdFailedToLoad += failed; },
                (loaded, failed) => { banner.OnAdLoaded -= loaded; banner.OnAdFailedToLoad -= failed; });

            if (result != LoadResult.Loaded)
            {
                return new Sample("banner", [], false, $"initial load: {result}");
            }

            var handler = banner.Handler ?? throw new InvalidOperationException("The loaded banner has no handler.");
            return new Sample("banner", [new WeakReference(banner), new WeakReference(handler)], true, "removed from layout");
        }
        finally
        {
            // Exercise normal layout removal, which does not explicitly disconnect the handler.
            await MainThread.InvokeOnMainThreadAsync(() => host.Clear());
        }
    }

    private static async Task<LoadResult> AwaitLoadAsync(
        Action load,
        Action<EventHandler, EventHandler<IAdError>> subscribe,
        Action<EventHandler, EventHandler<IAdError>> unsubscribe)
    {
        var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler loaded = (_, _) => completion.TrySetResult(null);
        EventHandler<IAdError> failed = (_, error) => completion.TrySetResult(error.Message);
        subscribe(loaded, failed);

        try
        {
            await MainThread.InvokeOnMainThreadAsync(load);
            string? error;
            try
            {
                error = await completion.Task.WaitAsync(LoadTimeout);
            }
            catch (TimeoutException)
            {
                return LoadResult.TimedOut;
            }

            if (error is null)
            {
                return LoadResult.Loaded;
            }

            // GMA can also report a simulator timeout as "Invalid request".
            if (error.Contains("No ad to show", StringComparison.OrdinalIgnoreCase)
                || error.Contains("No fill", StringComparison.OrdinalIgnoreCase)
                || error.Contains("Invalid request", StringComparison.OrdinalIgnoreCase))
            {
                return LoadResult.NoFill;
            }

            throw new InvalidOperationException($"A lifetime test ad failed to load: {error}");
        }
        finally
        {
            unsubscribe(loaded, failed);
        }
    }

    private static async Task CollectAsync(List<Sample> samples)
    {
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            // NSObject peers can be released on the main thread. Let it process releases
            // between collections and wait for finalizers off the main thread.
            await Task.Delay(500);
            await Task.Run(static () =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            });

            if (samples.All(sample => sample.References.All(reference => !reference.IsAlive)))
            {
                return;
            }
        }
    }

    private enum LoadResult { Loaded, NoFill, TimedOut }

    private sealed record Sample(string Format, WeakReference[] References, bool Completed, string Detail);
}
#endif
