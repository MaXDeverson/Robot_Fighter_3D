using System;
using UnityEngine;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// CPU and GPU time of one frame, as <see cref="FrameTimingManager"/> reported it. Zero means "not reported".
    /// </summary>
    public readonly struct FrameTimingSample
    {
        public FrameTimingSample(float cpuMs, float gpuMs)
        {
            CpuMs = cpuMs;
            GpuMs = gpuMs;
        }

        /// <summary>
        /// CPU work of the frame in milliseconds: the slower of the main thread and the render thread, or 0.
        /// </summary>
        public float CpuMs { get; }

        /// <summary>GPU time of the frame in milliseconds, or 0.</summary>
        public float GpuMs { get; }

        public static FrameTimingSample From(in FrameTiming timing)
        {
            // Time the main thread spent blocked on Present is the GPU or the display holding it up, not CPU work,
            // so it is taken out; otherwise a GPU bound frame would read as CPU bound as well.
            double mainThread = timing.cpuMainThreadFrameTime - timing.cpuMainThreadPresentWaitTime;
            double cpu = Math.Max(mainThread, timing.cpuRenderThreadFrameTime);

            return new FrameTimingSample((float)Math.Max(0d, cpu), (float)Math.Max(0d, timing.gpuFrameTime));
        }
    }
}
