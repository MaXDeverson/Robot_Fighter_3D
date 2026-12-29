using System;
using System.Collections.Generic;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// The start-up calibration: measures the game on its current quality level and steps the level down until
    /// one holds up, or the lowest level allowed is reached. It never raises the level, unless the service is set to
    /// force one: then a run skips the measuring, switches straight to that level and only warms it up.
    /// </summary>
    public interface IAdaptivePerformance
    {
        AdaptivePerformanceState State { get; }

        /// <summary>True while warming up or sampling.</summary>
        bool IsRunning { get; }

        /// <summary>Seconds left of the current warmup or window; 0 outside them.</summary>
        float StateTimeLeft { get; }

        /// <summary>The level the last run started on, or -1 before the first run.</summary>
        int StartQualityLevel { get; }

        int CurrentQualityLevel { get; }

        /// <summary>The config's floor, clamped to the levels that exist.</summary>
        int MinQualityLevel { get; }

        AdaptivePerformanceConfig Config { get; }

        /// <summary>What the window being measured has seen so far; empty outside sampling.</summary>
        FrameStats CurrentWindow { get; }

        /// <summary>Every window of the last run, in order. At most one per quality level.</summary>
        IReadOnlyList<MeasurementResult> History { get; }

        event Action<AdaptivePerformanceState> StateChanged;

        /// <summary>
        /// Raised continuously while running: 0 at the start of a run, 1 when it completes, never going back.
        /// Each warmup and window fills most of what is left of the bar at a steady pace, as if it were the last;
        /// on the lowest level allowed it fills all of it.
        /// </summary>
        event Action<float> ProgressChanged;

        /// <summary>
        /// Raised after each window is judged. On a downgrade, the new level is already applied.
        /// </summary>
        event Action<MeasurementResult> WindowMeasured;

        event Action Completed;

        /// <summary>
        /// Starts a run from the current level (or the forced one), dropping the history of the last one. The service
        /// calls this itself on <c>Start</c> unless told not to.
        /// </summary>
        void Run();
    }
}
