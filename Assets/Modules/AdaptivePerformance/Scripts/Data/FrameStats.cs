namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Averages over a run of frames: what one measurement window saw.
    /// </summary>
    public readonly struct FrameStats
    {
        public FrameStats(int frameCount, float durationSeconds, float worstFrameMs, float cpuFrameMs, float gpuFrameMs)
        {
            FrameCount = frameCount;
            DurationSeconds = durationSeconds;
            WorstFrameMs = worstFrameMs;
            CpuFrameMs = cpuFrameMs;
            GpuFrameMs = gpuFrameMs;
        }

        public int FrameCount { get; }

        /// <summary>Unscaled time the frames took, in seconds.</summary>
        public float DurationSeconds { get; }

        /// <summary>Frames over time rather than an average of per-frame FPS, so a long hitch weighs what it cost.</summary>
        public float AverageFps => DurationSeconds > 0f ? FrameCount / DurationSeconds : 0f;

        /// <summary>The longest single frame, in milliseconds.</summary>
        public float WorstFrameMs { get; }

        /// <summary>Average CPU work per frame in milliseconds, or 0 when the platform reported none.</summary>
        public float CpuFrameMs { get; }

        /// <summary>Average GPU time per frame in milliseconds, or 0 when the platform reported none.</summary>
        public float GpuFrameMs { get; }

        public bool HasCpuTime => CpuFrameMs > 0f;

        public bool HasGpuTime => GpuFrameMs > 0f;

        public override string ToString()
        {
            string cpu = HasCpuTime ? $"{CpuFrameMs:0.0} ms" : "n/a";
            string gpu = HasGpuTime ? $"{GpuFrameMs:0.0} ms" : "n/a";
            return $"{AverageFps:0.0} FPS, CPU {cpu}, GPU {gpu}, worst frame {WorstFrameMs:0} ms, " +
                   $"{FrameCount} frames in {DurationSeconds:0.0} s";
        }
    }
}
