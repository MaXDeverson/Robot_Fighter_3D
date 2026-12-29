namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Accumulates frames into a <see cref="FrameStats"/>. Plain C#: feed it once per frame, read it, reset it.
    /// </summary>
    public sealed class FrameStatsSampler
    {
        private int _frames;
        private double _elapsedSeconds;
        private float _worstFrameMs;

        // Counted apart from _frames: a platform may report CPU or GPU time on some frames and not others, and a
        // missing value must not drag the average towards zero.
        private double _cpuMsSum;
        private int _cpuFrames;
        private double _gpuMsSum;
        private int _gpuFrames;

        public float ElapsedSeconds => (float)_elapsedSeconds;

        public void AddFrame(float deltaTime, FrameTimingSample timing)
        {
            _frames++;
            _elapsedSeconds += deltaTime;

            float frameMs = deltaTime * 1000f;
            if (frameMs > _worstFrameMs)
                _worstFrameMs = frameMs;

            if (timing.CpuMs > 0f)
            {
                _cpuMsSum += timing.CpuMs;
                _cpuFrames++;
            }

            if (timing.GpuMs > 0f)
            {
                _gpuMsSum += timing.GpuMs;
                _gpuFrames++;
            }
        }

        public FrameStats GetStats()
        {
            float cpuMs = _cpuFrames > 0 ? (float)(_cpuMsSum / _cpuFrames) : 0f;
            float gpuMs = _gpuFrames > 0 ? (float)(_gpuMsSum / _gpuFrames) : 0f;
            return new FrameStats(_frames, (float)_elapsedSeconds, _worstFrameMs, cpuMs, gpuMs);
        }

        public void Reset()
        {
            _frames = 0;
            _elapsedSeconds = 0d;
            _worstFrameMs = 0f;
            _cpuMsSum = 0d;
            _cpuFrames = 0;
            _gpuMsSum = 0d;
            _gpuFrames = 0;
        }
    }
}
