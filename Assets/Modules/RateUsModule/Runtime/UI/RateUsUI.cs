using System;
using Coffee.UIEffects;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

namespace Game.RateUs
{
    /// <summary>
    /// The window that asks for a rating: "Do you like this game? Rate us please!", Rate and Not now. It pops in part by
    /// part — the card, the potato over it with the sun rays behind, the text, the stars (<see cref="RateUsStars"/>), the
    /// buttons — and keeps moving gently until the player answers: the potato bobs, the rays turn, the stars float and
    /// glint, Rate breathes and a shine runs over it. The potato, the halo, the rays and the shine are optional: the
    /// window works without them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The buttons take no taps until they are in: the window comes up in the middle of play, under a finger that may be
    /// tapping already. Tapping the dimmed background does nothing for the same reason.
    /// </para>
    /// <para>
    /// Everything runs on unscaled time: an ad may hold <c>Time.timeScale</c> at zero. The window's parts keep the
    /// positions they have in the prefab; the animation moves them around those.
    /// </para>
    /// </remarks>
    public sealed class RateUsUI : MonoBehaviour, IRateUsView
    {
        private const float TwoPi = Mathf.PI * 2f;

        // The window's first frame is long, with its shaders to load: it must not skip the way in.
        private const float MaxFrameTime = 0.05f;

        private enum State
        {
            Hidden,
            Open,
            Closing,
        }

        [Header("Window")]
        [SerializeField]
        [Tooltip("Everything below the canvas: switched off while the window is hidden.")]
        private GameObject _window;

        [SerializeField]
        [Tooltip("On the window: the buttons take taps only through it, once they are in.")]
        private CanvasGroup _windowGroup;

        [SerializeField]
        [Tooltip("The dimmed background.")]
        private CanvasGroup _overlay;

        [SerializeField]
        [Tooltip("The card with everything on it; pops in and out as a whole.")]
        private CanvasGroup _card;

        [Header("Content")]
        [SerializeField]
        [Tooltip("Optional. The glow and the rays behind the potato, under the card's background.")]
        private CanvasGroup _halo;

        [SerializeField]
        [Tooltip("Optional. The rays in the halo: they keep turning.")]
        private RectTransform _rays;

        [SerializeField]
        [Tooltip("Optional. The potato over the top edge of the card.")]
        private RectTransform _mascot;

        [SerializeField]
        private CanvasGroup _title;

        [SerializeField]
        private CanvasGroup _message;

        [SerializeField]
        [Tooltip("The row of stars: a picture only, it takes no taps.")]
        private RateUsStars _stars;

        [Header("Buttons")]
        [SerializeField]
        private Button _rateButton;

        [SerializeField]
        private Button _notNowButton;

        [SerializeField]
        [Tooltip("Optional. On Rate, with a Shiny transition: the bright stripe that runs over the button.")]
        private UIEffect _rateShine;

        [FoldoutGroup("Window Animation")]
        [SerializeField]
        [HideLabel]
        [InlineProperty]
        private RateUsWindowSettings _windowAnimation = new RateUsWindowSettings();

        [FoldoutGroup("Stars Animation")]
        [SerializeField]
        [HideLabel]
        [InlineProperty]
        private RateUsStarsSettings _starsAnimation = new RateUsStarsSettings();

        [FoldoutGroup("Buttons Animation")]
        [SerializeField]
        [HideLabel]
        [InlineProperty]
        private RateUsButtonsSettings _buttonsAnimation = new RateUsButtonsSettings();

        private State _state = State.Hidden;
        private float _openTime;
        private float _closeTime;
        private Action _onRate;
        private Action _onNotNow;

        private RectTransform _rateTransform;
        private RectTransform _notNowTransform;
        private RateUsPressFeedback _ratePress;
        private RateUsPressFeedback _notNowPress;
        private Vector2 _mascotPosition;
        private Vector2 _titlePosition;
        private Vector2 _messagePosition;

        /// <inheritdoc />
        public bool IsOpen => _state == State.Open;

        private void Awake()
        {
            _rateTransform = (RectTransform)_rateButton.transform;
            _notNowTransform = (RectTransform)_notNowButton.transform;
            _ratePress = _rateButton.GetComponent<RateUsPressFeedback>();
            _notNowPress = _notNowButton.GetComponent<RateUsPressFeedback>();

            if (_mascot != null)
                _mascotPosition = _mascot.anchoredPosition;

            _titlePosition = ((RectTransform)_title.transform).anchoredPosition;
            _messagePosition = ((RectTransform)_message.transform).anchoredPosition;


            _rateButton.onClick.AddListener(OnRateClicked);
            _notNowButton.onClick.AddListener(OnNotNowClicked);

            Hide();
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
            _openTime += deltaTime;

            if (_state == State.Open && !_windowGroup.interactable && _openTime >= _buttonsAnimation.InteractableAt)
                _windowGroup.interactable = true;

            if (_state == State.Closing)
            {
                _closeTime += deltaTime;
                if (_closeTime >= _windowAnimation.CloseDuration)
                {
                    Hide();
                    return;
                }
            }

            Animate();
        }

        /// <inheritdoc />
        public void Open(Action onRate, Action onNotNow)
        {
            _onRate = onRate;
            _onNotNow = onNotNow;
            _state = State.Open;
            _openTime = 0f;
            _closeTime = 0f;

            _windowGroup.interactable = false;
            _window.SetActive(true);
            enabled = true;
            _stars.Restart(_starsAnimation);
            Animate();
        }

        /// <inheritdoc />
        public void Close()
        {
            if (_state != State.Open)
                return;

            _state = State.Closing;
            _closeTime = 0f;
            _windowGroup.interactable = false;
            _onRate = null;
            _onNotNow = null;
        }

        private void Hide()
        {
            _state = State.Hidden;
            _windowGroup.interactable = false;
            _window.SetActive(false);
            enabled = false;
        }

        private void OnRateClicked()
        {
            Answer(_onRate);
        }

        private void OnNotNowClicked()
        {
            Answer(_onNotNow);
        }

        private void Answer(Action callback)
        {
            if (_state != State.Open)
                return;

            // One answer per Open, whatever the callback does.
            _onRate = null;
            _onNotNow = null;
            callback?.Invoke();
        }

        private void Animate()
        {
            float time = _openTime;

            float overlayAlpha = RateUsEase.OutCubic(time / _windowAnimation.OverlayFadeIn);
            float cardAlpha = Mathf.Clamp01(time / _windowAnimation.CardFadeIn);
            float cardScale = Mathf.LerpUnclamped(_windowAnimation.CardStartScale, 1f,
                RateUsEase.OutBack(RateUsEase.Progress(time, 0f, _windowAnimation.CardPopDuration)));

            if (_state == State.Closing)
            {
                float closing = _closeTime / _windowAnimation.CloseDuration;
                overlayAlpha *= 1f - RateUsEase.OutCubic(closing);
                cardAlpha *= 1f - RateUsEase.InCubic(closing);
                cardScale *= Mathf.LerpUnclamped(1f, _windowAnimation.CardEndScale, RateUsEase.InBack(closing));
            }

            _overlay.alpha = overlayAlpha;
            _card.alpha = cardAlpha;
            _card.transform.localScale = Vector3.one * cardScale;

            AnimateHalo(time);
            AnimateMascot(time);
            AnimateText(_title, _titlePosition, RateUsEase.Progress(time, _windowAnimation.TitleDelay, _windowAnimation.TextDuration));
            AnimateText(_message, _messagePosition, RateUsEase.Progress(time, _windowAnimation.MessageDelay, _windowAnimation.TextDuration));
            _stars.Animate(time);
            AnimateButtons(time);
        }

        private void AnimateHalo(float time)
        {
            if (_halo != null)
            {
                float progress = RateUsEase.Progress(time, _windowAnimation.HaloDelay, _windowAnimation.HaloDuration);
                _halo.alpha = RateUsEase.OutCubic(progress);
                _halo.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, RateUsEase.OutBack(progress));
            }

            if (_rays != null)
                _rays.localEulerAngles = new Vector3(0f, 0f, -_windowAnimation.RaysDegreesPerSecond * time);
        }

        private void AnimateMascot(float time)
        {
            if (_mascot == null)
                return;

            // Drops in spinning and overshooting, then bobs and sways: both start from zero, so there is no jump.
            float progress = RateUsEase.Progress(time, _windowAnimation.MascotDelay, _windowAnimation.MascotDuration);
            float idle = Mathf.Max(0f, time - (_windowAnimation.MascotDelay + _windowAnimation.MascotDuration));
            float bob = Mathf.Sin(idle * TwoPi / _windowAnimation.MascotBobPeriod) * _windowAnimation.MascotBobHeight;
            float sway = Mathf.Sin(idle * TwoPi / _windowAnimation.MascotSwayPeriod) * _windowAnimation.MascotSwayDegrees;

            float drop = Mathf.LerpUnclamped(_windowAnimation.MascotDropHeight, 0f, RateUsEase.OutCubic(progress));
            _mascot.anchoredPosition = _mascotPosition + new Vector2(0f, drop + bob);
            _mascot.localScale = Vector3.one * RateUsEase.OutBack(progress, 2.2f);
            _mascot.localEulerAngles = new Vector3(0f, 0f,
                Mathf.LerpUnclamped(_windowAnimation.MascotStartDegrees, 0f, RateUsEase.OutBack(progress)) + sway);
        }

        private void AnimateText(CanvasGroup text, Vector2 position, float progress)
        {
            float eased = RateUsEase.OutCubic(progress);
            var transform = (RectTransform)text.transform;

            text.alpha = eased;
            transform.anchoredPosition = position + new Vector2(0f, (eased - 1f) * _windowAnimation.TextRise);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(_windowAnimation.TextStartScale, 1f, RateUsEase.OutBack(progress));
        }

        private void AnimateButtons(float time)
        {
            float notNowPop = RateUsEase.Progress(time, _buttonsAnimation.NotNowDelay, _buttonsAnimation.ButtonPopDuration);
            float notNow = RateUsEase.OutBack(notNowPop, _buttonsAnimation.ButtonPopOvershoot);
            _notNowTransform.localScale = Vector3.one * (notNow * PressScale(_notNowPress));

            float rateIdle = Mathf.Max(0f, time - (_buttonsAnimation.RateDelay + _buttonsAnimation.ButtonPopDuration));
            float breathe = (1f - Mathf.Cos(rateIdle * TwoPi / _buttonsAnimation.RateBreathePeriod)) * 0.5f * _buttonsAnimation.RateBreatheScale;
            float ratePop = RateUsEase.Progress(time, _buttonsAnimation.RateDelay, _buttonsAnimation.ButtonPopDuration);
            float rate = RateUsEase.OutBack(ratePop, _buttonsAnimation.ButtonPopOvershoot);
            _rateTransform.localScale = Vector3.one * (rate * (1f + breathe) * PressScale(_ratePress));

            if (_rateShine != null)
            {
                // Waits off the left edge between the sweeps.
                float sweep = Mathf.Repeat(rateIdle - _buttonsAnimation.ShineDelay, _buttonsAnimation.ShinePeriod) / _buttonsAnimation.ShineDuration;
                if (rateIdle < _buttonsAnimation.ShineDelay || sweep > 1f)
                    sweep = 0f;

                _rateShine.transitionRate = Mathf.SmoothStep(0f, 1f, sweep);
            }
        }

        private static float PressScale(RateUsPressFeedback press)
        {
            return press != null ? press.Scale : 1f;
        }
    }
}
