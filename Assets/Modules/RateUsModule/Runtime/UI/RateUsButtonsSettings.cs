using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Every number of the buttons' animation in <see cref="RateUsUI"/>, kept apart from its code. The defaults are the
    /// values the animation was made with. All times are in seconds (unscaled).
    /// </summary>
    [Serializable]
    public sealed class RateUsButtonsSettings
    {
        private const string Seconds = "s";
        private const string AppearGroup = "Appearing";
        private const string BreatheGroup = "Rate Button Breathing";
        private const string ShineGroup = "Rate Button Shine";

        // ── Appearing ────────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(AppearGroup, CenterLabel = true)]
        [LabelText("Not Now Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens Not now starts to pop in, best after the last star has landed.")]
        public float NotNowDelay = 0.92f;

        [BoxGroup(AppearGroup)]
        [LabelText("Rate Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens Rate starts to pop in, best after the last star has landed.")]
        public float RateDelay = 0.98f;

        [BoxGroup(AppearGroup)]
        [LabelText("Button Pop Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long each button takes to grow from nothing to full size.")]
        public float ButtonPopDuration = 0.34f;

        [BoxGroup(AppearGroup)]
        [LabelText("Button Pop Overshoot"), MinValue(0f)]
        [Tooltip("How far a button grows past its full size before it settles, where 0 means not at all.")]
        public float ButtonPopOvershoot = 1.2f;

        [BoxGroup(AppearGroup)]
        [LabelText("Buttons Clickable After"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the buttons start to take taps, so a finger already tapping does not answer by accident.")]
        public float InteractableAt = 1.2f;

        // ── Rate button breathing ────────────────────────────────────────────────────────────────────────────

        [BoxGroup(BreatheGroup, CenterLabel = true)]
        [LabelText("Rate Breathe Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one grow-and-shrink cycle of Rate takes once it has popped in.")]
        public float RateBreathePeriod = 1.3f;

        [BoxGroup(BreatheGroup)]
        [LabelText("Rate Breathe Amount"), MinValue(0f)]
        [Tooltip("How much bigger Rate gets at the top of a breath, where 0.05 means 5% bigger.")]
        public float RateBreatheScale = 0.045f;

        // ── Rate button shine ────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(ShineGroup, CenterLabel = true)]
        [LabelText("Rate Shine First Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after Rate has popped in the first shine runs over it.")]
        public float ShineDelay = 0.4f;

        [BoxGroup(ShineGroup)]
        [LabelText("Rate Shine Repeat Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("The time from the start of one shine to the start of the next.")]
        public float ShinePeriod = 2.8f;

        [BoxGroup(ShineGroup)]
        [LabelText("Rate Shine Sweep Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one shine takes to run across Rate.")]
        public float ShineDuration = 0.55f;
    }
}
