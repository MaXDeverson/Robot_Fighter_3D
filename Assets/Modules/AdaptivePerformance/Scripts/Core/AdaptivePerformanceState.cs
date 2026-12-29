namespace Game.AdaptivePerformance
{
    public enum AdaptivePerformanceState
    {
        /// <summary>Not run yet.</summary>
        Idle,

        /// <summary>Waiting out the warmup before the next window.</summary>
        WarmingUp,

        /// <summary>Measuring a window.</summary>
        Sampling,

        /// <summary>Done: a level passed, or the lowest level allowed was reached.</summary>
        Completed,
    }
}
