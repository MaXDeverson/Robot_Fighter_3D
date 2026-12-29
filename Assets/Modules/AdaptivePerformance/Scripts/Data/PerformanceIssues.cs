using System;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// What was wrong with a measurement window. Flags, because a slow frame is often slow on more than one count.
    /// </summary>
    [Flags]
    public enum PerformanceIssues
    {
        None = 0,

        /// <summary>Average FPS below <see cref="AdaptivePerformanceConfig.MinFps"/>.</summary>
        LowFps = 1 << 0,

        /// <summary>Average CPU work per frame above <see cref="AdaptivePerformanceConfig.MaxCpuFrameMs"/>.</summary>
        SlowCpu = 1 << 1,

        /// <summary>Average GPU time per frame above <see cref="AdaptivePerformanceConfig.MaxGpuFrameMs"/>.</summary>
        SlowGpu = 1 << 2,
    }
}
