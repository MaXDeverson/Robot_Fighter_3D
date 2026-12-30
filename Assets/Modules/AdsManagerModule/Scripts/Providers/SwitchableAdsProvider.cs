using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

namespace Game.Ads
{
    /// <summary>
    /// The stub and the real network behind one <see cref="IAdsProvider"/>: <see cref="IAdsStubSource"/> says which of
    /// the two the manager is talking to, and that can change while the game runs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each one is created the first time it is needed, so nothing that is never asked for is in the scene. Once created
    /// it stays: an SDK cannot be shut down, and it is ready at once if the switch comes back.
    /// </para>
    /// <para>
    /// With an offline provider given, it takes over from both while the device has no internet: the connection is
    /// looked at twice a second in <see cref="Tick"/>.
    /// </para>
    /// <para>
    /// A switch moves the banner across. A full screen ad on screen stays up and answers from the provider that showed
    /// it; the next one comes from the new provider.
    /// </para>
    /// </remarks>
    internal sealed class SwitchableAdsProvider : IAdsProvider, ITickable, IDisposable, IConsentFreeAdsProvider
    {
        private readonly Func<IAdsProvider> _createOffline;
        private readonly Func<bool> _isOffline;
        private IAdsProvider _offline;
        private float _nextConnectionCheck;

        private readonly IAdsStubSource _source;
        private readonly Func<IAdsProvider> _createStub;
        private readonly Func<IAdsProvider> _createNetwork;
        private readonly HashSet<IAdsProvider> _initialized = new HashSet<IAdsProvider>();

        private IAdsProvider _stub;
        private IAdsProvider _network;
        private IAdsProvider _active;

        // Set by the manager's Initialize, which waits for the player's privacy choices: nothing starts before that.
        private bool _started;
        private bool _bannerOnScreen;

        /// <summary>Creates the switch, and the provider the source asks for now.</summary>
        /// <param name="source">Which of the two is wanted.</param>
        /// <param name="createStub">Creates the stub.</param>
        /// <param name="createNetwork">Creates the real network.</param>
        public SwitchableAdsProvider(
            IAdsStubSource source,
            Func<IAdsProvider> createStub,
            Func<IAdsProvider> createNetwork)
            : this(source, createStub, createNetwork, null, null)
        {
        }

        /// <summary>Creates the switch with the offline stand-in: it takes over from the network while there is no internet.</summary>
        /// <param name="source">Which of the two is wanted.</param>
        /// <param name="createStub">Creates the stub.</param>
        /// <param name="createNetwork">Creates the real network.</param>
        /// <param name="createOffline">Creates the offline provider; <c>null</c> for none.</param>
        /// <param name="isOffline">Whether the device has no internet now.</param>
        public SwitchableAdsProvider(
            IAdsStubSource source,
            Func<IAdsProvider> createStub,
            Func<IAdsProvider> createNetwork,
            Func<IAdsProvider> createOffline,
            Func<bool> isOffline)
        {
            _source = source;
            _createStub = createStub;
            _createNetwork = createNetwork;
            _createOffline = createOffline;
            _isOffline = isOffline;

            _active = Wanted();
            _source.Changed += OnSourceChanged;
        }

        public string Network
        {
            get { return _active.Network; }
        }

        /// <summary>True while the offline stand-in is the one on screen.</summary>
        public bool WorksWithoutConsent
        {
            get { return IsConsentFree(_active); }
        }

        public bool HasLoadingAds
        {
            get { return _active.HasLoadingAds; }
        }

        public Rect BannerScreenArea
        {
            get { return _active.BannerScreenArea; }
        }

        public bool IsAdAvailable(AdType type)
        {
            return _active.IsAdAvailable(type);
        }

        public void Initialize()
        {
            _started = true;
            InitializeActive();
        }

        public void ShowBanner()
        {
            _bannerOnScreen = true;
            _active.ShowBanner();
        }

        public void HideBanner()
        {
            _bannerOnScreen = false;
            _active.HideBanner();
        }

        public void ShowInterstitial(Action<AdStatus> onClosed)
        {
            _active.ShowInterstitial(onClosed);
        }

        public void ShowRewarded(Action<AdStatus> onClosed)
        {
            _active.ShowRewarded(onClosed);
        }

        public void ShowLoadingAd(Action<AdStatus> onClosed)
        {
            _active.ShowLoadingAd(onClosed);
        }

        /// <summary>Twice a second: moves to the offline provider when the connection is lost, back when it returns.</summary>
        public void Tick()
        {
            if (_createOffline == null || Time.unscaledTime < _nextConnectionCheck)
            {
                return;
            }

            _nextConnectionCheck = Time.unscaledTime + 0.5f;
            CheckConnection();
        }

        /// <summary>Moves to the provider the connection and the source ask for now; <see cref="Tick"/> without the wait.</summary>
        internal void CheckConnection()
        {
            OnSourceChanged();
        }

        public void Dispose()
        {
            _source.Changed -= OnSourceChanged;
        }

        private void OnSourceChanged()
        {
            IAdsProvider wanted = Wanted();
            if (wanted == _active)
            {
                return;
            }

            if (_bannerOnScreen)
            {
                _active.HideBanner();
            }

            _active = wanted;
            InitializeActive();

            // A network not started yet (no consent) gets no banner: the manager hides it on its next look at the rules.
            if (_bannerOnScreen && (_initialized.Contains(_active) || IsConsentFree(_active)))
            {
                _active.ShowBanner();
            }

            Debug.Log("[Ads] Ads now come from '" + _active.Network + "'.");
        }

        private IAdsProvider Wanted()
        {
            // Offline wins over the stub too: with no internet there are no ads to keep away from.
            if (_createOffline != null && _isOffline())
            {
                return _offline ?? (_offline = _createOffline());
            }

            if (_source.UseStub)
            {
                return _stub ?? (_stub = _createStub());
            }

            return _network ?? (_network = _createNetwork());
        }

        private static bool IsConsentFree(IAdsProvider provider)
        {
            IConsentFreeAdsProvider free = provider as IConsentFreeAdsProvider;
            return free != null && free.WorksWithoutConsent;
        }

        private void InitializeActive()
        {
            // The interface promises one Initialize per provider, however many times the switch goes back and forth.
            if (_started && _initialized.Add(_active))
            {
                _active.Initialize();
            }
        }
    }
}
