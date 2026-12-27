using Plugin.AdMob.Configuration;
#if ANDROID
using Plugin.AdMob.Platforms.Android;
#elif IOS
using Plugin.AdMob.Platforms.iOS;
#endif

namespace Plugin.AdMob.Services;

// One gate per ad or handler. A newer request supersedes any load still waiting
// for consent or SDK initialization, without affecting independent ad instances.
internal sealed class ConsentGate(IAdConsentService adConsentService)
{
    private Action? _waiting;

    public bool CanRequestAds() => AdConfig.DisableConsentCheck || adConsentService.CanRequestAds();

    public void Cancel()
    {
        if (Interlocked.Exchange(ref _waiting, null) is not null)
        {
            adConsentService.OnConsentInfoUpdated -= OnConsentInfoUpdated;
        }

#if ANDROID || IOS
        _pending?.Cancel();
        _pending = null;
#endif
    }

    public void WhenAllowed(Action action)
    {
        Cancel();
        if (AdConfig.DisableConsentCheck)
        {
            action();
            return;
        }

        WaitForConsent(action);
    }

    private void WaitForConsent(Action action)
    {
        // Subscribe first. A grant arriving during the read must not leave the
        // request waiting for another update, even after deferred initialization.
        _waiting = action;
        adConsentService.OnConsentInfoUpdated += OnConsentInfoUpdated;
        TryResume();
    }

    private void OnConsentInfoUpdated(object? sender, IConsentInformation? e) => TryResume();

    private void TryResume()
    {
        var action = Volatile.Read(ref _waiting);
        if (action is null)
        {
            return;
        }

        bool allowed;
        try
        {
            allowed = CanRequestAds();
        }
        catch
        {
            RemoveWaiter(action);
            throw;
        }

        if (allowed && RemoveWaiter(action))
        {
            action();
        }
    }

    private bool RemoveWaiter(Action action)
    {
        if (!ReferenceEquals(Interlocked.CompareExchange(ref _waiting, null, action), action))
        {
            return false;
        }

        adConsentService.OnConsentInfoUpdated -= OnConsentInfoUpdated;
        return true;
    }

#if ANDROID || IOS
    private PendingLoad? _pending;

    public void Load(Action request, Action<Exception> onFailed)
    {
        WhenAllowed(() =>
        {
            MobileAdsInitialization.Start();
            Queue(request, onFailed);
        });
    }

    private void Queue(Action request, Action<Exception> onFailed)
    {
        var pending = new PendingLoad(this, request, onFailed);
        _pending = pending;
        AdMobInitializer.RunWhenInitialized(pending.Dispatch, pending.Fail);
    }

    // The initializer can outlive a disconnected view. Drop both callbacks
    // on cancellation so the queue no longer holds the view or its handler.
    private sealed class PendingLoad(ConsentGate gate, Action request, Action<Exception> onFailed)
    {
        private Action? _request = request;
        private Action<Exception>? _onFailed = onFailed;

        public void Cancel()
        {
            _request = null;
            _onFailed = null;
        }

        public void Dispatch()
        {
            if (_request is null)
            {
                return;
            }

            var allowed = gate.CanRequestAds();
            if (Interlocked.Exchange(ref _request, null) is not { } load || _onFailed is not { } failed)
            {
                return;
            }

            if (!allowed)
            {
                // Use the initializer again on an eligible update so a send exception
                // still reaches the usual platform failure callback.
                // Keep the failure callback until the immediate recheck succeeds.
                gate.WaitForConsent(() => gate.Queue(load, failed));
                _onFailed = null;
                return;
            }

            load();
            _onFailed = null;
        }

        public void Fail(Exception error) => Interlocked.Exchange(ref _onFailed, null)?.Invoke(error);
    }
#endif
}
