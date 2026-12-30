using System;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Asks for a rating when <see cref="RateUsConfig"/> says (once the player has played long enough, or at a moment
    /// the game reports once the player has reached a level): shows <see cref="RateUsUI"/> and on Rate opens the
    /// store's review window through <see cref="IMarketReview"/>, or, with
    /// <see cref="RateUsConfig.ShowRateUsUIOffer"/> off, opens the store's window straight away.
    /// </summary>
    /// <remarks>
    /// <para>
    /// In <see cref="RateUsShowMode.AfterPlayTime"/> the play time is counted per launch, in game time, so it stands
    /// still while an ad holds <c>Time.timeScale</c> at zero. In <see cref="RateUsShowMode.AtMomentFromLevel"/> there is
    /// no timer: the game reports its moments through <see cref="TryShowAtMoment"/>, and the level is read from the
    /// <see cref="IRateUsLevelSource"/> the game hands over in <see cref="SetLevelSource"/>. The game asks at most once
    /// a launch: "Not now" just closes the window, and the next launch asks again. The
    /// player counts as rated once the store's window has opened without an error; then the game never asks by itself
    /// again. The store does not say whether the player rated, or even whether its window was on the screen (past its
    /// quota it opens nothing and still reports no error), so nothing better can be known.
    /// </para>
    /// <para>
    /// The game asks only online, and the connection is checked again right before the store's window opens: offline
    /// it cannot load, so then it is not opened. Once the time is up and the device is offline, the manager waits for a
    /// connection, checking once a second; a moment reported offline passes, and a later one asks. The store's window is got ready before anything comes up; where the store
    /// cannot show one (no Google Play on the device, another platform) nothing comes up at all.
    /// </para>
    /// <para>
    /// Lives in the project context (<c>BootInstaller</c> creates it from <c>Prefabs/RateUsManager</c>), so the window,
    /// a child of this object, outlives scene loads.
    /// </para>
    /// </remarks>
    public sealed class RateUsManager : MonoBehaviour, IRateUsService
    {
        private const float OfflineRetrySeconds = 1f;

        [SerializeField]
        [Tooltip("When and how the game asks. Without one it never asks by itself.")]
        private RateUsConfig _config;

        [SerializeField]
        [Tooltip("Prefabs/RateUsUI — the window, created under this object the first time it is shown.")]
        private RateUsUI _uiPrefab;

        private IMarketReview _marketReview;
        private IRateUsStorage _storage;
        private IRateUsNetwork _network;
        private IRateUsView _view;
        private IRateUsLevelSource _levelSource;
        private float _playedSeconds;
        private float _offlineRetryIn;
        private bool _isAskedThisLaunch;
        private bool _isPreparing;
        private bool _isLaunching;
        private bool _isMissingConfigLogged;
        private bool _isMissingLevelSourceLogged;

        /// <inheritdoc />
        public event Action<bool> RatePressed;

        /// <inheritdoc />
        public event Action<bool> Rated;

        /// <inheritdoc />
        public event Action WindowShown;

        /// <inheritdoc />
        public bool IsOpen => _isLaunching || (_view != null && _view.IsOpen);

        /// <inheritdoc />
        public bool HasRated => Storage.HasRated;

        private IMarketReview MarketReview => _marketReview ??= CreateMarketReview();

        private IRateUsStorage Storage => _storage ??= new PlayerPrefsRateUsStorage();

        private IRateUsNetwork Network => _network ??= new UnityRateUsNetwork();

        // Without a config (Show by hand) the game's window comes first, as it always did.
        private bool IsOfferShown => _config == null || _config.ShowRateUsUIOffer;

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <inheritdoc />
        public void Show()
        {
            TryAsk();
        }

        /// <inheritdoc />
        public bool TryShowAtMoment()
        {
            if (_config == null || _config.ShowMode != RateUsShowMode.AtMomentFromLevel)
                return false;

            if (_isAskedThisLaunch || HasRated || !IsLevelReached())
                return false;

            return TryAsk();
        }

        /// <summary>
        /// Hands over the player's level, which <see cref="RateUsShowMode.AtMomentFromLevel"/> waits for. The game calls
        /// it once, as it creates the manager; the module itself has no DI.
        /// </summary>
        public void SetLevelSource(IRateUsLevelSource levelSource)
        {
            _levelSource = levelSource;
        }

        /// <summary>
        /// Has the answer kept in the game's own saves instead of PlayerPrefs. Called once, as the manager is created.
        /// </summary>
        public void SetStorage(IRateUsStorage storage)
        {
            _storage = storage;
        }

        /// <summary>Test hook: fills the manager without going through the serializer or the platform.</summary>
        internal void Setup(
            RateUsConfig config,
            IMarketReview marketReview,
            IRateUsStorage storage,
            IRateUsNetwork network,
            IRateUsView view,
            IRateUsLevelSource levelSource = null)
        {
            _config = config;
            _marketReview = marketReview;
            _storage = storage;
            _network = network;
            _view = view;
            _levelSource = levelSource;
        }

        /// <summary>Counts <paramref name="deltaTime"/> seconds of play and asks for a rating when they are enough.</summary>
        internal void Tick(float deltaTime)
        {
            if (_isAskedThisLaunch)
                return;

            if (_config == null)
            {
                if (!_isMissingConfigLogged)
                {
                    _isMissingConfigLogged = true;
                    Debug.LogError(
                        "[RateUs] No config assigned on '" + name + "', so the game never asks for a rating. " +
                        "Assign Configs/RateUsConfig.", this);
                }

                return;
            }

            // The other mode has no timer: it waits for the game's moments.
            if (_config.ShowMode != RateUsShowMode.AfterPlayTime)
                return;

            if (HasRated)
                return;

            _playedSeconds += deltaTime;
            if (_playedSeconds < _config.ShowAfterSeconds)
                return;

            // Show does nothing offline; the connection is asked about once a second, not every frame.
            _offlineRetryIn -= deltaTime;
            if (_offlineRetryIn > 0f)
                return;

            _offlineRetryIn = OfflineRetrySeconds;
            Show();
        }

        /// <summary>Gets the store's window ready and then asks; false, and nothing done, while busy or offline.</summary>
        private bool TryAsk()
        {
            // Offline it does not count as this launch's ask, so the timer or a later moment still asks once online.
            if (IsOpen || _isPreparing || !Network.IsOnline)
                return false;

            _isAskedThisLaunch = true;
            _isPreparing = true;
            MarketReview.Prepare(OnMarketReviewPrepared);
            return true;
        }

        private bool IsLevelReached()
        {
            int fromLevel = _config.ShowFromLevel;
            if (fromLevel <= 1)
                return true;

            if (_levelSource == null)
            {
                if (!_isMissingLevelSourceLogged)
                {
                    _isMissingLevelSourceLogged = true;
                    Debug.LogError(
                        "[RateUs] No level source set on '" + name + "', so the game never asks for a rating from " +
                        "level " + fromLevel + ". Hand one to RateUsManager.SetLevelSource as the manager is created.",
                        this);
                }

                return false;
            }

            return _levelSource.Level >= fromLevel;
        }

        private static IMarketReview CreateMarketReview()
        {
            // The one place that picks the store: another one goes here as another IMarketReview.
#if UNITY_ANDROID || UNITY_EDITOR
            return new GooglePlayReview();
#else
            return new NullMarketReview();
#endif
        }

        private void OnMarketReviewPrepared(bool isReady)
        {
            _isPreparing = false;

            // The store may answer after the game has begun to quit.
            if (this == null)
                return;

            if (!isReady)
                return;

            if (IsOfferShown)
            {
                IRateUsView view = GetOrCreateView();
                if (view == null)
                    return;

                view.Open(OnRate, OnNotNow);

                // Last: a listener that throws must not keep the window away.
                WindowShown?.Invoke();
                return;
            }

            // Straight to the store's window. If the connection went while it got ready, the player has seen nothing:
            // that is not this launch's ask, and the timer or a later moment asks again once online.
            if (!TryLaunchMarketReview(isTheAsk: true))
                _isAskedThisLaunch = false;
        }

        private IRateUsView GetOrCreateView()
        {
            if (_view != null)
                return _view;

            if (_uiPrefab == null)
            {
                Debug.LogError(
                    "[RateUs] No window prefab assigned on '" + name + "', so the player is never asked for a rating. " +
                    "Assign Prefabs/RateUsUI.", this);
                return null;
            }

            RateUsUI ui = Instantiate(_uiPrefab, transform);
            ui.name = _uiPrefab.name;
            _view = ui;
            return _view;
        }

        /// <summary>
        /// Opens the store's review window if the device is online; false, and nothing opened, offline, where the
        /// store's window cannot load.
        /// </summary>
        /// <param name="isTheAsk">
        /// The store's window is the first the player sees (the offer is off), so its opening is
        /// <see cref="WindowShown"/>; behind Rate the game's window was that already.
        /// </param>
        private bool TryLaunchMarketReview(bool isTheAsk)
        {
            if (!Network.IsOnline)
                return false;

            _isLaunching = true;
            MarketReview.Launch(isLaunched => OnMarketReviewLaunched(isLaunched, isTheAsk));
            return true;
        }

        private void OnMarketReviewLaunched(bool isLaunched, bool isTheAsk)
        {
            _isLaunching = false;

            if (!isLaunched)
                return;

            // That the store's window opened is all the store tells, so that is what counts as rated.
            Storage.SetRated();

            if (isTheAsk)
                WindowShown?.Invoke();

            // Not the ask: the store's window came behind Rate in the game's window.
            bool isAfterRatePress = !isTheAsk;
            Rated?.Invoke(isAfterRatePress);
        }

        private void OnRate()
        {
            _view.Close();

            // Offline Rate counts like "Not now": the store's window is not opened and the next launch asks again.
            bool isOnline = TryLaunchMarketReview(isTheAsk: false);

            // Last: a listener that throws must not keep the window up or the store's window away.
            RatePressed?.Invoke(isOnline);
        }

        private void OnNotNow()
        {
            _view.Close();
        }
    }
}
