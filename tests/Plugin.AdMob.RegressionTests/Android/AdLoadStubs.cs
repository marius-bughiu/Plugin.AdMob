namespace Plugin.AdMob;

// Stand in for the platform load so the tests can observe which ads the services start.
internal partial class AppOpenAd
{
    public void Load() => OnAdLoaded?.Invoke(this, EventArgs.Empty);
}

internal partial class InterstitialAd
{
    public void Load() => OnAdLoaded?.Invoke(this, EventArgs.Empty);
}

internal partial class RewardedAd
{
    public void Load() => OnAdLoaded?.Invoke(this, EventArgs.Empty);
}

internal partial class RewardedInterstitialAd
{
    public void Load() => OnAdLoaded?.Invoke(this, EventArgs.Empty);
}
