using Plugin.AdMob.Configuration;

namespace Plugin.AdMob.Services;

/// <summary>
/// A service used for managing interstitial ads.
/// </summary>
public interface IInterstitialAdService
{
    /// <summary>
    /// True when an ad is ready to be presented to the user. Turns false once the ad is shown or expires.
    /// </summary>
    public bool IsAdLoaded { get; }

    /// <summary>
    /// Creates an interstitial ad instance given the specified ad unit ID. If no ad unit ID is specified, <see cref="AdConfig.DefaultInterstitialAdUnitId" /> will be used.
    /// </summary>
    /// <param name="adUnitId">The ad unit ID.</param>
    /// <returns>An interstitial ad instance.</returns>
    IInterstitialAd CreateAd(string? adUnitId = null);

    /// <summary>
    /// Preloads an ad given the specified ad unit ID. If no ad unit ID is specified, <see cref="AdConfig.DefaultInterstitialAdUnitId" /> will be used. If consent doesn't allow ad requests yet, the ad is loaded as soon as it does.
    /// </summary>
    /// <param name="adUnitId">The ad unit ID.</param>
    void PrepareAd(string? adUnitId = null);

    /// <summary>
    /// Displays the already prepared ad. Does nothing if no ad was prepared.
    /// </summary>
    void ShowAd();

    /// <summary>
    /// Raised when an ad is loaded, after calling <see cref="PrepareAd" />. 
    /// You can now call <see cref="ShowAd" /> to present the ad to the user.
    /// Note: This is not a catch-all event handler. When using <see cref="CreateAd" />, you should register to the ad loaded
    /// event handler of the IInterstitialAd returned by the method.
    /// </summary>
    event EventHandler OnAdLoaded;

    /// <summary>
    /// Raised when the ad requested by <see cref="PrepareAd" /> fails to load.
    /// Note: This is not a catch-all event handler. When using <see cref="CreateAd" />, you should register to the ad failed to load
    /// event handler of the IInterstitialAd returned by the method.
    /// </summary>
    event EventHandler<IAdError> OnAdFailedToLoad;
}

internal class InterstitialAdService(IAdConsentService _adConsentService) 
    : IInterstitialAdService
{
    private IInterstitialAd? _interstitialAd;
    private ConsentGate? _preparedGate;

    public bool IsAdLoaded => _interstitialAd?.IsLoaded ?? false;

    public event EventHandler? OnAdLoaded;
    public event EventHandler<IAdError>? OnAdFailedToLoad;

    public IInterstitialAd CreateAd(string? adUnitId = null) => CreateAd(adUnitId, new(_adConsentService));

    private static IInterstitialAd CreateAd(string? adUnitId, ConsentGate gate)
    {
        adUnitId = GetAdUnitId(adUnitId);

        if (adUnitId is null)
        {
            throw new ArgumentNullException(nameof(adUnitId), "No ad unit ID was specified, and no default interstitial ad unit ID has been configured.");
        }

        return new InterstitialAd(adUnitId, gate);
    }

    public void PrepareAd(string? adUnitId = null)
    {
        if (_interstitialAd is not null)
        {
            _interstitialAd.OnAdLoaded -= OnAdLoadedInternal;
            _interstitialAd.OnAdFailedToLoad -= OnAdFailedToLoadInternal;
            _interstitialAd = null;
        }

        // Retrying a previous event sender must not cancel the next prepared ad.
        var gate = new ConsentGate(_adConsentService);
        Interlocked.Exchange(ref _preparedGate, gate)?.Cancel();
        gate.WhenAllowed(() =>
        {
            var interstitialAd = CreateAd(adUnitId, gate);
            interstitialAd.OnAdLoaded += OnAdLoadedInternal;
            interstitialAd.OnAdFailedToLoad += OnAdFailedToLoadInternal;

            _interstitialAd = interstitialAd;
            interstitialAd.Load();
        });
    }

    public void ShowAd()
    {
        _interstitialAd?.Show();
    }

    private static string? GetAdUnitId(string? adUnitId)
    {
#if ANDROID || IOS
        if (AdConfig.UseTestAdUnitIds)
        {
            return AdMobTestAdUnits.Interstitial;
        }

        return adUnitId ?? AdConfig.DefaultInterstitialAdUnitId;
#else
        return adUnitId ?? string.Empty;
#endif
    }

    private void OnAdLoadedInternal(object? sender, EventArgs e)
    {
        OnAdLoaded?.Invoke(sender, e);
    }

    private void OnAdFailedToLoadInternal(object? sender, IAdError e)
    {
        OnAdFailedToLoad?.Invoke(sender, e);
    }
}
