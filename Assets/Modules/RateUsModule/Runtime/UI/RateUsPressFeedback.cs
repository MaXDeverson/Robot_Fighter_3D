using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.RateUs
{
    /// <summary>
    /// Squeezes a button while the finger is on it. Only works out the <see cref="Scale"/>: <see cref="RateUsUI"/>,
    /// which animates the same button, applies it.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class RateUsPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private const float Sharpness = 28f;

        [SerializeField]
        [Range(0.7f, 1f)]
        [Tooltip("The button's scale while it is held.")]
        private float _pressedScale = 0.92f;

        private Selectable _selectable;
        private bool _isHeld;
        private bool _isInside;

        /// <summary>1 at rest, down to the pressed scale while held.</summary>
        public float Scale { get; private set; } = 1f;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        private void OnDisable()
        {
            _isHeld = false;
            _isInside = false;
            Scale = 1f;
        }

        private void Update()
        {
            bool isPressed = _isHeld && _isInside && _selectable.IsInteractable();
            float target = isPressed ? _pressedScale : 1f;
            Scale = Mathf.Lerp(Scale, target, 1f - Mathf.Exp(-Sharpness * Time.unscaledDeltaTime));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isHeld = true;
            _isInside = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isHeld = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isInside = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isInside = false;
        }
    }
}
