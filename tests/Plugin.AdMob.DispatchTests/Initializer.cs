namespace Plugin.AdMob
{
    static class MobileAdsInitialization
    {
        internal static void Start() { }
    }
}

#if ANDROID
namespace Plugin.AdMob.Platforms.Android
#else
namespace Plugin.AdMob.Platforms.iOS
#endif
{
    static class AdMobInitializer
    {
        private static readonly List<Action> Pending = [];
        private static bool _ready;
        internal static readonly List<string> Loads = [];
        internal static bool ThrowOnLoad;

        internal static void RunWhenInitialized(Action load, Action<Exception> failed)
        {
            void Dispatch()
            {
                try { load(); }
                catch (Exception ex) { failed(ex); }
            }

            if (_ready) Dispatch();
            else Pending.Add(Dispatch);
        }

        internal static void Complete()
        {
            _ready = true;
            foreach (var dispatch in Pending)
            {
                dispatch();
                dispatch();
            }
            Pending.Clear();
        }

        internal static void Send(string id)
        {
            Loads.Add(id);
            if (ThrowOnLoad) throw new InvalidOperationException("Synthetic load failure");
        }
    }
}
