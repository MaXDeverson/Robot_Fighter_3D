using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Every number of the stars' animation in <see cref="RateUsStars"/>, kept apart from its code. It is set up on
    /// <see cref="RateUsUI"/>, next to the rest of the window's animation. The defaults are the values the animation was
    /// made with. All times are in seconds from the window's Open.
    /// </summary>
    [Serializable]
    public sealed class RateUsStarsSettings
    {
        private const string Seconds = "s";
        private const string OrderGroup = "Landing Order";
        private const string SlotsGroup = "Dark Slots";
        private const string FallGroup = "Star Fall";
        private const string ImpactGroup = "Landing Impact";
        private const string HopGroup = "Hop Along the Row";
        private const string FloatGroup = "Idle Float";
        private const string GlintGroup = "Idle Glint";
        private const string LightGroup = "Light Behind the Row";

        // ── Landing order ────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(OrderGroup, CenterLabel = true)]
        [LabelText("First Star Landing Time"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the first star lands.")]
        public float FirstLanding = 0.6f;

        [BoxGroup(OrderGroup)]
        [LabelText("Time Between Landings"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("The pause between one star landing and the next one landing.")]
        public float LandingStagger = 0.14f;

        // ── Dark slots ───────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(SlotsGroup, CenterLabel = true)]
        [LabelText("Slots Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the window opens the first dark slot starts to pop in.")]
        public float SlotsDelay = 0.2f;

        [BoxGroup(SlotsGroup)]
        [LabelText("Time Between Slots"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("The pause between one dark slot starting to pop in and the next one.")]
        public float SlotsStagger = 0.03f;

        [BoxGroup(SlotsGroup)]
        [LabelText("Slot Pop Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long each dark slot takes to grow to full size.")]
        public float SlotPopDuration = 0.26f;

        // ── Star fall ────────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(FallGroup, CenterLabel = true)]
        [LabelText("Star Fall Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long a star falls, counted back from its landing.")]
        public float FallDuration = 0.2f;

        [BoxGroup(FallGroup)]
        [LabelText("Star Fade In Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long a star takes to become fully visible from the start of its fall.")]
        public float FallFadeDuration = 0.08f;

        [BoxGroup(FallGroup)]
        [LabelText("Star Fall Start Scale"), MinValue(0f)]
        [Tooltip("The size of a star at the start of its fall, where 1 is its size in the row.")]
        public float FallStartScale = 2.2f;

        [BoxGroup(FallGroup)]
        [LabelText("Star Fall Height"), SuffixLabel("px", true)]
        [Tooltip("How far above its place a star starts its fall.")]
        public float FallHeight = 70f;

        [BoxGroup(FallGroup)]
        [LabelText("Star Fall Spin"), SuffixLabel("°", true)]
        [Tooltip("The angle a star turns through on its way down, with neighbours spinning in opposite ways.")]
        public float FallSpinDegrees = 30f;

        // ── Landing impact ───────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(ImpactGroup, CenterLabel = true)]
        [LabelText("Squash Amount"), Range(0f, 1f)]
        [Tooltip("How much wider and lower a star gets right after it lands.")]
        public float SquashAmount = 0.3f;

        [BoxGroup(ImpactGroup)]
        [LabelText("Squash Frequency"), SuffixLabel("Hz", true), MinValue(0f)]
        [Tooltip("How many times per second a landed star wobbles between wide and tall.")]
        public float SquashFrequency = 4f;

        [BoxGroup(ImpactGroup)]
        [LabelText("Squash Damping"), MinValue(0f)]
        [Tooltip("How quickly the wobble of a landed star dies out, where more means sooner.")]
        public float SquashDamping = 9f;

        [BoxGroup(ImpactGroup)]
        [LabelText("White Flash Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the white flash on a landed star takes to fade away.")]
        public float FlashDuration = 0.32f;

        [BoxGroup(ImpactGroup)]
        [LabelText("White Flash Strength"), Range(0f, 1f)]
        [Tooltip("How white a star turns at the moment it lands.")]
        public float FlashStrength = 0.8f;

        [BoxGroup(ImpactGroup)]
        [LabelText("Neighbour Shake Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long a landing shakes the stars that are already in.")]
        public float ShakeDuration = 0.26f;

        [BoxGroup(ImpactGroup)]
        [LabelText("Neighbour Shake Amount"), MinValue(0f)]
        [Tooltip("How much bigger the nearest star gets from a landing, where 0.1 means 10% bigger.")]
        public float ShakeScale = 0.1f;

        [BoxGroup(ImpactGroup)]
        [LabelText("Neighbour Shake Falloff"), Range(0f, 1f)]
        [Tooltip("The share of the shake left for each further star, where 1 means no weakening.")]
        public float ShakeFalloff = 0.55f;

        // ── Hop along the row ────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(HopGroup, CenterLabel = true)]
        [LabelText("Hop Start Delay"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("How long after the last landing the hop starts to run along the row.")]
        public float HopDelay = 0.12f;

        [BoxGroup(HopGroup)]
        [LabelText("Time Between Hops"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("The pause between one star starting its hop and the next one.")]
        public float HopStagger = 0.06f;

        [BoxGroup(HopGroup)]
        [LabelText("Star Hop Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the hop of one star takes.")]
        public float HopDuration = 0.34f;

        [BoxGroup(HopGroup)]
        [LabelText("Star Hop Height"), SuffixLabel("px", true)]
        [Tooltip("How high a star jumps at the top of its hop.")]
        public float HopHeight = 26f;

        [BoxGroup(HopGroup)]
        [LabelText("Star Hop Growth"), MinValue(0f)]
        [Tooltip("How much bigger a star gets at the top of its hop, where 0.1 means 10% bigger.")]
        public float HopScale = 0.14f;

        // ── Idle float ───────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(FloatGroup, CenterLabel = true)]
        [LabelText("Float Ramp Up Time"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the floating takes to reach full strength from the start of the hop.")]
        public float FloatFadeIn = 0.5f;

        [BoxGroup(FloatGroup)]
        [LabelText("Float Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one up-and-down float of a star takes.")]
        public float FloatPeriod = 2.4f;

        [BoxGroup(FloatGroup)]
        [LabelText("Float Height"), SuffixLabel("px", true)]
        [Tooltip("How far a star moves up and down from its place while it floats.")]
        public float FloatHeight = 5f;

        [BoxGroup(FloatGroup)]
        [LabelText("Float Offset Per Star"), SuffixLabel("rad", true)]
        [Tooltip("How far each star is out of step with the one before it, so they do not float in unison.")]
        public float FloatPhase = 0.7f;

        [BoxGroup(FloatGroup)]
        [LabelText("Sway Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one left-and-right sway of a star takes.")]
        public float SwayPeriod = 3.1f;

        [BoxGroup(FloatGroup)]
        [LabelText("Sway Angle"), SuffixLabel("°", true)]
        [Tooltip("How far a star tilts to each side while it sways.")]
        public float SwayDegrees = 2.5f;

        // ── Idle glint ───────────────────────────────────────────────────────────────────────────────────────

        [BoxGroup(GlintGroup, CenterLabel = true)]
        [LabelText("Glint Repeat Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("The time from the start of one glint along the row to the start of the next.")]
        public float GlintPeriod = 3.2f;

        [BoxGroup(GlintGroup)]
        [LabelText("Time Between Stars"), SuffixLabel(Seconds, true), MinValue(0f)]
        [Tooltip("The pause between the glint starting on one star and on the next one.")]
        public float GlintStagger = 0.1f;

        [BoxGroup(GlintGroup)]
        [LabelText("Glint Time Per Star"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the glint takes to run over one star.")]
        public float GlintDuration = 0.5f;

        [BoxGroup(GlintGroup)]
        [LabelText("Glint Growth"), MinValue(0f)]
        [Tooltip("How much bigger a star gets in the middle of its glint, where 0.1 means 10% bigger.")]
        public float GlintScale = 0.08f;

        // ── Light behind the row ─────────────────────────────────────────────────────────────────────────────

        [BoxGroup(LightGroup, CenterLabel = true)]
        [LabelText("Light Rise Time Per Star"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long the light takes to brighten by one star's share after that star lands.")]
        public float LightRiseDuration = 0.3f;

        [BoxGroup(LightGroup)]
        [LabelText("Light Breathe Period"), SuffixLabel(Seconds, true), MinValue(0.01f)]
        [Tooltip("How long one dim-and-brighten cycle of the light takes.")]
        public float LightBreathePeriod = 2.2f;

        [BoxGroup(LightGroup)]
        [LabelText("Light Breathe Depth"), Range(0f, 1f)]
        [Tooltip("How much of its brightness the light loses at the dimmest point of a breath.")]
        public float LightBreatheDepth = 0.25f;

        [BoxGroup(LightGroup)]
        [LabelText("Light Hop Growth"), MinValue(0f)]
        [Tooltip("How much bigger the light gets during the hop along the row, where 0.1 means 10% bigger.")]
        public float LightHopScale = 0.12f;
    }
}
