using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Ads
{
    /// <summary>
    /// Stands in for the ad network while the player has no internet: a banner strip with a countdown and, when
    /// the countdown runs out, a full screen "Please check internet connection" notice whose OK button works only after a
    /// few seconds. Rewarded ads are never available.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Lives on <c>Prefabs/OfflineAdsProvider</c>, created by the <see cref="SwitchableAdsProvider"/> under the
    /// <c>ProjectContext</c> the first time the connection is lost. The timers run on unscaled time.
    /// </para>
    /// <para>
    /// The notice comes from the banner countdown, not from the manager's rules: it is shown on its own while the banner is
    /// on screen, and the countdown starts over once OK is pressed. A notice the manager asked for
    /// (<see cref="ShowInterstitial"/>) is the same screen. It covers the whole screen and takes every tap.
    /// </para>
    /// <para>
    /// The manager pauses the game for the ads it asked for, but knows nothing of a notice the countdown brought up, in
    /// the middle of a fight. This one holds the game (time and sound) for those itself, see <see cref="HoldGame"/>.
    /// </para>
    /// </remarks>
    internal sealed class OfflineAdsProvider : MonoBehaviour, IAdsProvider, IConsentFreeAdsProvider
    {
        // Filled by GetWorldCorners: bottom left, top left, top right, bottom right.
        private static readonly Vector3[] Corners = new Vector3[4];

        [Header("Timer")]
        [SerializeField]
        [Min(1f)]
        [Tooltip("Seconds the banner counts down before the notice comes up.")]
        private float _bannerSeconds = 30f;

        [SerializeField]
        [Min(0f)]
        [Tooltip("Seconds the OK button of the notice stays disabled.")]
        private float _okDelaySeconds = 5f;

        [SerializeField]
        [Tooltip("Hold the game, time and sound, while a notice the countdown brought up is on screen. One the manager " +
                 "asked for is paused by the manager (AdsConfig Pause Game).")]
        private bool _pauseGame = true;

        [Header("View")]
        [SerializeField]
        [Tooltip("The banner strip, anchored to the top of the screen; moved down under the display cutout. " +
                 "Off until the manager shows it.")]
        private GameObject _banner;

        [SerializeField]
        [Tooltip("Seconds left on the banner, in its top right corner.")]
        private Text _bannerTimer;

        [SerializeField]
        [Tooltip("Grows and shrinks back every second of the countdown. Its pivot is what it grows from.")]
        private RectTransform _bannerTimerPulse;

        [SerializeField]
        [Range(1f, 1.5f)]
        [Tooltip("How big the timer gets at the top of the pulse; 1 for no pulse.")]
        private float _pulseScale = 1.2f;

        [SerializeField]
        [Range(0.05f, 1f)]
        [Tooltip("Seconds one pulse takes, the rest of the second the timer stands still.")]
        private float _pulseSeconds = 0.4f;

        [SerializeField]
        [Tooltip("The full screen notice. Off until it is shown.")]
        private GameObject _fullscreen;

        [SerializeField]
        [Tooltip("Closes the notice; disabled for the first seconds.")]
        private Button _okButton;

        [SerializeField]
        [Tooltip("The OK button's label: 'OK (5s)' while it waits, 'OK' after.")]
        private Text _okLabel;

        private bool _bannerOnScreen;
        private float _bannerLeft;
        private bool _noticeUp;
        private float _okLeft;

        // The manager's callback while it asked for the notice; null for one the banner countdown started.
        private Action<AdStatus> _onClosed;

        // A notice the countdown brought up holds the game itself. What it stopped, to be put back; 0: nothing to put back.
        private bool _holdsGame;
        private float _heldTimeScale;
        private float _heldVolume;

        public string Network
        {
            get { return "offline"; }
        }

        /// <summary>Loads and sends nothing: shown before the player's privacy choices too (UMP never answers offline).</summary>
        public bool WorksWithoutConsent
        {
            get { return true; }
        }

        /// <summary>Whether the full screen notice is on screen.</summary>
        internal bool IsNoticeUp
        {
            get { return _noticeUp; }
        }

        /// <summary>Seconds left on the banner countdown.</summary>
        internal float BannerSecondsLeft
        {
            get { return _bannerLeft; }
        }

        /// <summary>Never one: the start of the game does not wait for it.</summary>
        public bool HasLoadingAds
        {
            get { return false; }
        }

        public bool IsAdAvailable(AdType type)
        {
            // Rewarded does not work offline; the notice and the strip are always there to show. A game that opens on
            // the "check your connection" notice is not a loading ad, so there is none.
            return type != AdType.Rewarded && type != AdType.LoadingAd;
        }

        public void Initialize()
        {
        }

        public void ShowBanner()
        {
            _bannerOnScreen = true;
            _bannerLeft = _bannerSeconds;
            SetActive(_banner, true);
            FitBanner();
            RefreshBannerTimer();
        }

        public void HideBanner()
        {
            _bannerOnScreen = false;
            SetActive(_banner, false);
        }

        public Rect BannerScreenArea
        {
            get
            {
                if (_banner == null || !_banner.activeInHierarchy)
                {
                    return Rect.zero;
                }

                // The strip is on a Screen Space Overlay canvas, where world space is screen pixels.
                ((RectTransform)_banner.transform).GetWorldCorners(Corners);
                return Rect.MinMaxRect(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
            }
        }

        public void ShowInterstitial(Action<AdStatus> onClosed)
        {
            if (_noticeUp || !isActiveAndEnabled)
            {
                onClosed(AdStatus.Failed);
                return;
            }

            _onClosed = onClosed;
            ShowNotice();
        }

        public void ShowRewarded(Action<AdStatus> onClosed)
        {
            onClosed(AdStatus.NotReady);
        }

        public void ShowLoadingAd(Action<AdStatus> onClosed)
        {
            onClosed(AdStatus.NotReady);
        }

        private void Awake()
        {
            // The prefab may have been saved with a panel left on while it was being edited.
            SetActive(_banner, false);
            SetActive(_fullscreen, false);
            _bannerLeft = _bannerSeconds;

            if (_okButton != null)
            {
                _okButton.onClick.AddListener(OnOkClicked);
            }
        }

        private void OnEnable()
        {
            // A notice cut short by switching this object off must not come back with it.
            if (!_noticeUp)
            {
                SetActive(_fullscreen, false);
            }
        }

        private void OnDestroy()
        {
            if (_okButton != null)
            {
                _okButton.onClick.RemoveListener(OnOkClicked);
            }
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;

            if (_noticeUp)
            {
                HoldGame();
                UpdateOk(delta);
                return;
            }

            if (!_bannerOnScreen)
            {
                return;
            }

            _bannerLeft -= delta;
            FitBanner();
            RefreshBannerTimer();
            if (_bannerLeft <= 0f)
            {
                _holdsGame = _pauseGame;
                ShowNotice();
                HoldGame();
            }
        }

        private void OnDisable()
        {
            if (_noticeUp)
            {
                // Hidden with the GameObject switching off; the panel itself is left for Awake/ShowNotice to set.
                CloseNotice(AdStatus.Failed, false);
            }
        }

        private void ShowNotice()
        {
            _noticeUp = true;
            _okLeft = _okDelaySeconds;

            SetActive(_fullscreen, true);
            if (_okButton != null)
            {
                _okButton.interactable = _okLeft <= 0f;
            }

            RefreshOkLabel();
        }

        private void UpdateOk(float delta)
        {
            if (_okLeft <= 0f)
            {
                return;
            }

            _okLeft = Mathf.Max(0f, _okLeft - delta);
            if (_okLeft <= 0f && _okButton != null)
            {
                _okButton.interactable = true;
            }

            RefreshOkLabel();
        }

        private void OnOkClicked()
        {
            if (_noticeUp && _okLeft <= 0f)
            {
                CloseNotice(AdStatus.Completed, true);
            }
        }

        /// <summary>
        /// Stops the time and the sound, and looks again every frame: a slow motion that ends on real time, or an ad of
        /// the network closing under the notice, would start the game behind it. The last value set is the one put back.
        /// </summary>
        private void HoldGame()
        {
            if (!_holdsGame)
            {
                return;
            }

            if (Time.timeScale > 0f)
            {
                _heldTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }

            if (AudioListener.volume > 0f)
            {
                _heldVolume = AudioListener.volume;
                AudioListener.volume = 0f;
            }
        }

        private void ReleaseGame()
        {
            if (!_holdsGame)
            {
                return;
            }

            // Zero when it was stopped already, by a pause menu: it stays stopped.
            _holdsGame = false;
            if (_heldTimeScale > 0f)
            {
                Time.timeScale = _heldTimeScale;
            }

            if (_heldVolume > 0f)
            {
                AudioListener.volume = _heldVolume;
            }

            _heldTimeScale = 0f;
            _heldVolume = 0f;
        }

        private void CloseNotice(AdStatus status, bool hidePanel)
        {
            _noticeUp = false;
            ReleaseGame();
            _bannerLeft = _bannerSeconds;
            RefreshBannerTimer();
            if (hidePanel)
            {
                SetActive(_fullscreen, false);
            }

            Action<AdStatus> onClosed = _onClosed;
            _onClosed = null;
            if (onClosed != null)
            {
                onClosed(status);
            }
        }

        /// <summary>
        /// Puts the strip against the top of the safe area, under the display cutout, where AdMob puts its banner too.
        /// Looked at every frame while it is up: the safe area changes when the device turns, unannounced.
        /// </summary>
        private void FitBanner()
        {
            if (_banner == null || Screen.height <= 0)
            {
                return;
            }

            RectTransform rect = (RectTransform)_banner.transform;
            RectTransform canvas = rect.parent as RectTransform;
            if (canvas == null)
            {
                return;
            }

            // Pixels to canvas units: the canvas covers the whole screen.
            float cutout = (Screen.height - Screen.safeArea.yMax) * canvas.rect.height / Screen.height;
            Vector2 position = rect.anchoredPosition;
            if (!Mathf.Approximately(position.y, -cutout))
            {
                position.y = -cutout;
                rect.anchoredPosition = position;
            }
        }

        private void RefreshBannerTimer()
        {
            if (_bannerTimer != null)
            {
                _bannerTimer.text = Mathf.CeilToInt(Mathf.Max(0f, _bannerLeft)).ToString(CultureInfo.InvariantCulture);
            }

            if (_bannerTimerPulse != null)
            {
                float scale = PulseScale(_bannerLeft, _pulseScale, _pulseSeconds);
                _bannerTimerPulse.localScale = new Vector3(scale, scale, 1f);
            }
        }

        /// <summary>
        /// The size of the timer: up fast and back slower from the moment the number changes, 1 for the rest of the second.
        /// Follows from the seconds left alone, so it cannot drift from the number.
        /// </summary>
        internal static float PulseScale(float secondsLeft, float peak, float duration)
        {
            float left = Mathf.Max(0f, secondsLeft);
            float progress = (Mathf.Ceil(left) - left) / duration;
            return progress < 1f ? 1f + (peak - 1f) * Mathf.Sin(Mathf.PI * Mathf.Sqrt(progress)) : 1f;
        }

        private void RefreshOkLabel()
        {
            if (_okLabel != null)
            {
                _okLabel.text = _okLeft > 0f
                    ? "OK (" + Mathf.CeilToInt(_okLeft).ToString(CultureInfo.InvariantCulture) + "s)"
                    : "OK";
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
