using Coffee.UIEffects;
using Coffee.UIExtensions;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// The row of stars of <see cref="RateUsUI"/>. They wait dark in their slots, then the gold ones fall in from the
    /// left, one by one, each landing with a bang: it squashes and flashes white, throws sparks and a ring, and the
    /// stars already in shake. The last one sends a hop along the row and a shower of little stars. After that they
    /// float, the light behind them breathes, a glint runs along them now and then and sparkles come and go around them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A picture only, it takes no taps: Google forbids asking for a star rating before its own sheet.
    /// </para>
    /// <para>
    /// Everything but the stars is optional: the slots, the light, the particles, and UIEffect on a star (a Shiny
    /// transition and an Additive color filter, for the glint and the flash). The filters stay on and only their
    /// strength is animated: every set of filters is a shader variant, and the build has the ones seen in the editor.
    /// </para>
    /// </remarks>
    public sealed class RateUsStars : MonoBehaviour
    {
        private const float TwoPi = Mathf.PI * 2f;

        [Title("Parts")]
        [SerializeField]
        [Tooltip("The gold stars, from the left. They land in this order.")]
        private RectTransform[] _stars = new RectTransform[0];

        [SerializeField]
        [Tooltip("Optional. The dark stars under the gold ones.")]
        private RectTransform[] _slots = new RectTransform[0];

        [SerializeField]
        [Tooltip("Optional. The soft light behind the row: grows with every star.")]
        private CanvasGroup _light;

        [Header("Particles")]
        [SerializeField]
        [Tooltip("Optional. Renders the systems below; without it the stars land quietly.")]
        private UIParticle _particles;

        [SerializeField]
        [Tooltip("Optional. Emitted at every landing, from the star.")]
        private ParticleSystem _sparks;

        [SerializeField]
        [Tooltip("Optional. Emitted at every landing, from the star.")]
        private ParticleSystem _rings;

        [SerializeField]
        [Tooltip("Optional. Emitted at every landing, from the star.")]
        private ParticleSystem _flashes;

        [SerializeField]
        [Tooltip("Optional. Emitted once, at the last landing, from the middle of the row.")]
        private ParticleSystem _shower;

        [SerializeField]
        [Tooltip("Optional. Its emission is on from the last landing on: the sparkles around the row.")]
        private ParticleSystem _twinkles;

        [SerializeField]
        [Min(1)]
        [Tooltip("How many sparks a landing throws.")]
        private int _sparksPerLanding = 14;

        [SerializeField]
        [Min(1)]
        [Tooltip("How many little stars the last landing throws.")]
        private int _showerCount = 26;

        private RateUsStarsSettings _settings;
        private Vector2[] _homes;
        private CanvasRenderer[] _renderers;
        private UIEffect[] _effects;
        private int _landed;

        private float LastLanding => LandingTime(_stars.Length - 1);

        private float HopStart => LastLanding + _settings.HopDelay;

        private void Awake()
        {
            _homes = new Vector2[_stars.Length];
            _renderers = new CanvasRenderer[_stars.Length];
            _effects = new UIEffect[_stars.Length];

            for (int i = 0; i < _stars.Length; i++)
            {
                _homes[i] = _stars[i].anchoredPosition;
                _renderers[i] = _stars[i].GetComponent<CanvasRenderer>();
                _effects[i] = _stars[i].GetComponent<UIEffect>();
            }
        }

        /// <summary>Back to the start, before the window plays its way in with <paramref name="settings"/>.</summary>
        public void Restart(RateUsStarsSettings settings)
        {
            _settings = settings;
            _landed = 0;

            if (_particles == null)
                return;

            // Clear also pauses them, and what is emitted later would hang in the air: Play runs them again.
            _particles.Clear();
            _particles.Play();
            SetTwinkling(false);
        }

        /// <summary>Sets everything for <paramref name="time"/> seconds from the window's Open.</summary>
        public void Animate(float time)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                // Gone once its star is in: the star moves around, and a dark star would peek out from under it.
                float pop = RateUsEase.Progress(time, _settings.SlotsDelay + i * _settings.SlotsStagger, _settings.SlotPopDuration);
                _slots[i].localScale = Vector3.one * (time < LandingTime(i) ? RateUsEase.OutBack(pop) : 0f);
            }

            for (int i = 0; i < _stars.Length; i++)
                AnimateStar(i, time);

            AnimateLight(time);

            // In a loop: a long frame may pass more than one landing.
            while (_landed < _stars.Length && time >= LandingTime(_landed))
            {
                Land(_landed);
                _landed++;
            }
        }

        private float LandingTime(int index)
        {
            return _settings.FirstLanding + index * _settings.LandingStagger;
        }

        private void AnimateStar(int index, float time)
        {
            float landing = LandingTime(index);
            float fall = RateUsEase.Progress(time, landing - _settings.FallDuration, _settings.FallDuration);
            float falling = 1f - RateUsEase.InQuad(fall);
            float sinceLanding = time - landing;

            float hop = RateUsEase.Bump(time - HopStart - index * _settings.HopStagger, _settings.HopDuration);
            float glint = GlintProgress(index, time);
            float scale = Mathf.LerpUnclamped(1f, _settings.FallStartScale, falling)
                * (1f + _settings.ShakeScale * Shake(index, time) + _settings.HopScale * hop + _settings.GlintScale * Mathf.Sin(Mathf.PI * glint));

            // Wider and lower right after the landing, then the other way round, dying out.
            float squash = _settings.SquashAmount * RateUsEase.Wobble(sinceLanding, _settings.SquashFrequency, _settings.SquashDamping);
            _stars[index].localScale = new Vector3(scale * (1f + squash), scale * (1f - squash), 1f);

            float idle = time - HopStart;
            float settled = RateUsEase.OutCubic(idle / _settings.FloatFadeIn);
            float bob = Mathf.Sin(idle * TwoPi / _settings.FloatPeriod + index * _settings.FloatPhase) * _settings.FloatHeight * settled;
            float sway = Mathf.Sin(idle * TwoPi / _settings.SwayPeriod + index * _settings.FloatPhase) * _settings.SwayDegrees * settled;
            float height = _settings.FallHeight * falling + _settings.HopHeight * hop + bob;
            _stars[index].anchoredPosition = _homes[index] + new Vector2(0f, height);

            // Neighbours spin opposite ways on their way down.
            float spin = _settings.FallSpinDegrees * (index % 2 == 0 ? 1f : -1f) * (1f - RateUsEase.OutCubic(fall));
            _stars[index].localEulerAngles = new Vector3(0f, 0f, spin + sway);

            float visible = Mathf.Clamp01((time - (landing - _settings.FallDuration)) / _settings.FallFadeDuration);
            _renderers[index].SetAlpha(visible);

            UIEffect effect = _effects[index];
            if (effect != null)
            {
                float flash = 1f - RateUsEase.OutCubic(sinceLanding / _settings.FlashDuration);
                effect.colorIntensity = sinceLanding < 0f ? 0f : _settings.FlashStrength * flash;
                effect.transitionRate = glint;
            }
        }

        /// <summary>How much the landings of the stars after this one shake it: less from further away.</summary>
        private float Shake(int index, float time)
        {
            float shake = 0f;
            for (int i = index + 1; i < _stars.Length; i++)
            {
                float strength = Mathf.Pow(_settings.ShakeFalloff, i - index - 1);
                shake += strength * RateUsEase.Bump(time - LandingTime(i), _settings.ShakeDuration);
            }

            return shake;
        }

        /// <summary>How far the glint has run over this star, from 0 to 1; 0 between the glints.</summary>
        private float GlintProgress(int index, float time)
        {
            float glintTime = time - HopStart - _settings.HopDuration - index * _settings.GlintStagger;
            if (glintTime < 0f)
                return 0f;

            float progress = Mathf.Repeat(glintTime, _settings.GlintPeriod) / _settings.GlintDuration;
            return progress < 1f ? progress : 0f;
        }

        private void AnimateLight(float time)
        {
            if (_light == null)
                return;

            float risen = 0f;
            for (int i = 0; i < _stars.Length; i++)
                risen += RateUsEase.OutCubic(RateUsEase.Progress(time, LandingTime(i), _settings.LightRiseDuration));

            // Starts at the top of the wave, so it does not jump when the breathing begins.
            float idle = Mathf.Max(0f, time - HopStart);
            float breathe = (1f - Mathf.Cos(idle * TwoPi / _settings.LightBreathePeriod)) * 0.5f * _settings.LightBreatheDepth;
            _light.alpha = risen / _stars.Length * (1f - breathe);

            float hop = RateUsEase.Bump(time - HopStart, _settings.HopDuration + _settings.HopStagger * _stars.Length);
            _light.transform.localScale = Vector3.one * (1f + _settings.LightHopScale * hop);
        }

        private void Land(int index)
        {
            if (_particles == null)
                return;

            var emitParams = new ParticleSystem.EmitParams
            {
                position = ParticlePosition(_stars[index]),
                applyShapeToPosition = true,
            };

            if (_flashes != null)
                _flashes.Emit(emitParams, 1);

            if (_rings != null)
                _rings.Emit(emitParams, 1);

            if (_sparks != null)
                _sparks.Emit(emitParams, _sparksPerLanding);

            if (index < _stars.Length - 1)
                return;

            if (_shower != null)
            {
                emitParams.position = ParticlePosition(_stars[index / 2]);
                _shower.Emit(emitParams, _showerCount);
            }

            SetTwinkling(true);
        }

        private void SetTwinkling(bool isOn)
        {
            if (_twinkles == null)
                return;

            ParticleSystem.EmissionModule emission = _twinkles.emission;
            emission.enabled = isOn;
        }

        /// <summary>Where <paramref name="target"/> is for the particles: UIParticle scales their space up.</summary>
        private Vector3 ParticlePosition(Transform target)
        {
            Transform holder = _particles.transform;
            Vector3 offset = holder.parent.InverseTransformPoint(target.position) - holder.localPosition;
            return new Vector3(offset.x, offset.y, 0f) / _particles.scale;
        }
    }
}
