namespace Game.AdaptivePerformance
{
    /// <summary>
    /// The verdict on one measurement window, and what the calibration did about it.
    /// </summary>
    public readonly struct MeasurementResult
    {
        public MeasurementResult(int qualityLevel, int nextQualityLevel, FrameStats stats, PerformanceIssues issues)
        {
            QualityLevel = qualityLevel;
            NextQualityLevel = nextQualityLevel;
            Stats = stats;
            Issues = issues;
        }

        /// <summary>The quality level the window was measured on.</summary>
        public int QualityLevel { get; }

        /// <summary>
        /// The level after the verdict: one lower on a downgrade, otherwise the same — including a failed window on
        /// the lowest level allowed, which has nowhere left to go.
        /// </summary>
        public int NextQualityLevel { get; }

        public FrameStats Stats { get; }

        public PerformanceIssues Issues { get; }

        public bool Passed => Issues == PerformanceIssues.None;

        public bool Downgraded => NextQualityLevel < QualityLevel;
    }
}
