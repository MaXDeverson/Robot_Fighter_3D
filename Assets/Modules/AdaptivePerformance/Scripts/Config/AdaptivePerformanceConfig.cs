using UnityEngine;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Thresholds and timing for the start-up calibration <see cref="AdaptivePerformanceService"/> runs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A window is bad when any one of its numbers is over the line: average FPS under <see cref="MinFps"/>, or
    /// average CPU or GPU time per frame over its budget. CPU and GPU are judged on their own so the verdict says
    /// which side of the frame was the bottleneck. A platform that does not report one of them has that check
    /// skipped, not failed.
    /// </para>
    /// <para>
    /// <see cref="MinFps"/> has to stay under <c>Application.targetFrameRate</c>. The game asks for 120 in
    /// <c>GameBoot</c> (on the web, the browser's pace: the display's refresh rate); a scene that leaves it at the mobile default of 30 fails every window and ends on the
    /// lowest level.
    /// </para>
    /// <para>
    /// The physics rate per quality level is applied by <see cref="PhysicsRateApplier"/>, on every launch and not only
    /// while the calibration runs.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "AdaptivePerformanceConfig", menuName = "Adaptive Performance/Config")]
    public sealed class AdaptivePerformanceConfig : ScriptableObject
    {
        [Header("Thresholds")]
        [Min(1f)]
        [Tooltip("A window whose average FPS is below this is bad. Keep it under Application.targetFrameRate.")]
        [SerializeField] private float _minFps = 45f;

        [Min(1f)]
        [Tooltip("Average CPU work per frame, in milliseconds, above which a window is bad. The slower of the main " +
                 "and render threads counts.")]
        [SerializeField] private float _maxCpuFrameMs = 22f;

        [Min(1f)]
        [Tooltip("Average GPU time per frame, in milliseconds, above which a window is bad.")]
        [SerializeField] private float _maxGpuFrameMs = 22f;

        [Header("Timing")]
        [Min(0f)]
        [Tooltip("Seconds ignored before every window: at the start, after a quality change, a scene load and a " +
                 "return from background. Covers loading and shader compile hitches.")]
        [SerializeField] private float _warmupSeconds = 3f;

        [Min(0.5f)]
        [Tooltip("Length of one measurement window, in seconds. Every quality level the run passes through gets one.")]
        [SerializeField] private float _sampleSeconds = 5f;

        [Header("Quality levels")]
        [Min(0)]
        [Tooltip("Lowest quality level the calibration may drop to, as an index in Project Settings > Quality.")]
        [SerializeField] private int _minQualityLevel;

        [Tooltip("Physics steps per second on every quality level, in the order of Project Settings > Quality (0 is the " +
                 "lowest). A level with no entry, or 0, keeps the Fixed Timestep of the project.")]
        [SerializeField] private int[] _physicsStepsPerSecond = { 30, 45, 50 };

        public float MinFps => _minFps;

        public float MaxCpuFrameMs => _maxCpuFrameMs;

        public float MaxGpuFrameMs => _maxGpuFrameMs;

        public float WarmupSeconds => _warmupSeconds;

        public float SampleSeconds => _sampleSeconds;

        public int MinQualityLevel => _minQualityLevel;

        /// <summary>The physics rate set for <paramref name="level"/>; false if it keeps the project's own.</summary>
        public bool TryGetPhysicsStepsPerSecond(int level, out int stepsPerSecond)
        {
            bool hasEntry = _physicsStepsPerSecond != null && level >= 0 && level < _physicsStepsPerSecond.Length;
            stepsPerSecond = hasEntry ? _physicsStepsPerSecond[level] : 0;
            return stepsPerSecond > 0;
        }

        public PerformanceIssues Evaluate(in FrameStats stats)
        {
            var issues = PerformanceIssues.None;

            if (stats.AverageFps < _minFps)
                issues |= PerformanceIssues.LowFps;
            if (stats.HasCpuTime && stats.CpuFrameMs > _maxCpuFrameMs)
                issues |= PerformanceIssues.SlowCpu;
            if (stats.HasGpuTime && stats.GpuFrameMs > _maxGpuFrameMs)
                issues |= PerformanceIssues.SlowGpu;

            return issues;
        }
    }
}
