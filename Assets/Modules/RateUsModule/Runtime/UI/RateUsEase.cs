using UnityEngine;

namespace Game.RateUs
{
    /// <summary>The easing curves of the window's animation, on a progress from 0 to 1.</summary>
    internal static class RateUsEase
    {
        public static float OutCubic(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        public static float InCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        /// <summary>Speeds up all the way: something falling.</summary>
        public static float InQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        /// <summary>Overshoots the end by a little and settles back: the pop of the window and its parts.</summary>
        public static float OutBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        /// <summary>Pulls back a little before leaving.</summary>
        public static float InBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t);
            return (overshoot + 1f) * t * t * t - overshoot * t * t;
        }

        /// <summary>From 0 up to 1 and back down over <paramref name="duration"/>; 0 outside of it.</summary>
        public static float Bump(float time, float duration)
        {
            return time > 0f && time < duration ? Mathf.Sin(Mathf.PI * time / duration) : 0f;
        }

        /// <summary>Swings around 0 and dies out, from 1 at time 0; 0 before that: what has just landed.</summary>
        public static float Wobble(float time, float frequency, float damping)
        {
            return time < 0f ? 0f : Mathf.Exp(-damping * time) * Mathf.Cos(Mathf.PI * 2f * frequency * time);
        }

        /// <summary>The progress of a step that starts at <paramref name="delay"/> and lasts <paramref name="duration"/>.</summary>
        public static float Progress(float time, float delay, float duration)
        {
            return Mathf.Clamp01((time - delay) / duration);
        }
    }
}
