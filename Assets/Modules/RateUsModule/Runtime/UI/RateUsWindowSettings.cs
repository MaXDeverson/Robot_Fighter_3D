using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Every number of the window's animation in <see cref="RateUsUI"/>, kept apart from its code: the background, the
    /// card, the halo, the potato and the text. The stars have <see cref="RateUsStarsSettings"/> and the buttons
    /// <see cref="RateUsButtonsSettings"/>. The defaults are the values the animation was made with. All times are in
    /// seconds (unscaled).
    /// </summary>
    [Serializable]
    public sealed class RateUsWindowSettings
    {
        private const string Seconds = "s";
        private const string BackgroundGroup = "Dimmed Background";
        private const string CardGroup = "Card";
        private const string HaloGroup = "Halo and Rays";
        private const string PotatoGroup = "Potato";
        private const string TextGroup = "Title and Message";
        private const string ClosingGroup = "Closing";

        // ── Dimmed background ────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(BackgroundGroup, CenterLabel = true)]
        [LabelText("Background Fade In Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the dimmed background takes to fade in after the window opens.")]
        public float OverlayFadeIn = 0.25f;

        // ── Card ─────────────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(CardGroup, CenterLabel = true)]
        [LabelText("Card Fade In Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the card takes to go from transparent to fully visible.")]
        public float CardFadeIn = 0.15f;

        [BoxGroup(CardGroup)]
        [LabelText("Card Pop Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the card takes to grow from its start scale to full size, with a small overshoot.")]
        public float CardPopDuration = 0.42f;

        [BoxGroup(CardGroup)]
        [LabelText("Card Start Scale"), MinValue(0f)]
        [Tooltip("The size of the card when it starts to pop in, where 1 is its full size.")]
        public float CardStartScale = 0.6f;

        // ── Halo and rays ────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(HaloGroup, CenterLabel = true)]
        [LabelText("Halo Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the halo behind the potato starts to appear.")]
        public float HaloDelay = 0.18f;

        [BoxGroup(HaloGroup)]
        [LabelText("Halo Appear Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the halo takes to fade in and grow to full size.")]
        public float HaloDuration = 0.5f;

        [BoxGroup(HaloGroup)]
        [LabelText("Rays Rotation Speed"), SuffixLabel("°/s", true)]
        [Tooltip("How fast the rays in the halo keep turning while the window is open.")]
        public float RaysDegreesPerSecond = 16f;

        // ── Potato ───────────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(PotatoGroup, CenterLabel = true)]
        [LabelText("Potato Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the potato starts to drop in.")]
        public float MascotDelay = 0.12f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Drop Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the potato takes to drop into its place while spinning and growing.")]
        public float MascotDuration = 0.5f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Drop Height"), SuffixLabel("px", true)]
        [Tooltip("How far above its place the potato starts its drop.")]
        public float MascotDropHeight = 160f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Start Angle"), SuffixLabel("°", true)]
        [Tooltip("The tilt of the potato at the start of its drop, which turns to zero by the landing.")]
        public float MascotStartDegrees = -35f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Bob Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one up-and-down bob of the potato takes after it has landed.")]
        public float MascotBobPeriod = 1.8f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Bob Height"), SuffixLabel("px", true)]
        [Tooltip("How far the potato moves up and down from its place while it bobs.")]
        public float MascotBobHeight = 10f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Sway Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one left-and-right sway of the potato takes after it has landed.")]
        public float MascotSwayPeriod = 2.6f;

        [BoxGroup(PotatoGroup)]
        [LabelText("Potato Sway Angle"), SuffixLabel("°", true)]
        [Tooltip("How far the potato tilts to each side while it sways.")]
        public float MascotSwayDegrees = 5f;

        // ── Title and message ────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(TextGroup, CenterLabel = true)]
        [LabelText("Title Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the title starts to appear.")]
        public float TitleDelay = 0.22f;

        [BoxGroup(TextGroup)]
        [LabelText("Message Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the message under the title starts to appear.")]
        public float MessageDelay = 0.3f;

        [BoxGroup(TextGroup)]
        [LabelText("Text Appear Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the title and the message each take to fade in, rise and grow.")]
        public float TextDuration = 0.32f;

        [BoxGroup(TextGroup)]
        [LabelText("Text Rise Distance"), SuffixLabel("px", true)]
        [Tooltip("How far below its place the text starts before it rises into position.")]
        public float TextRise = 28f;

        [BoxGroup(TextGroup)]
        [LabelText("Text Start Scale"), MinValue(0f)]
        [Tooltip("The size of the text when it starts to appear, where 1 is its full size.")]
        public float TextStartScale = 0.8f;

        // ── Closing ──────────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(ClosingGroup, CenterLabel = true)]
        [LabelText("Window Close Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the card and the dimmed background take to disappear after the player answers.")]
        public float CloseDuration = 0.24f;

        [BoxGroup(ClosingGroup)]
        [LabelText("Card End Scale"), MinValue(0f)]
        [Tooltip("The size the card shrinks to as it closes, where 1 is its full size.")]
        public float CardEndScale = 0.8f;
    }
}
