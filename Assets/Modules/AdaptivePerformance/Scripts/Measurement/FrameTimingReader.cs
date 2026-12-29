using UnityEngine;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Reads CPU and GPU frame times from <see cref="FrameTimingManager"/>, capturing at most once per frame.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>CaptureFrameTimings</c> is meant to be called once a frame, and more than one thing wants the numbers —
    /// the service and the test panel both do — so whoever asks first in a frame captures, and everyone after gets
    /// the same sample.
    /// </para>
    /// <para>
    /// Needs <b>Frame Timing Stats</b> on in Player Settings, which it is. The timings trail the current frame by a
    /// few frames; the warmup absorbs that. Anything the platform does not report comes back as 0 — GPU time in
    /// particular is missing on some Android GPUs and drivers.
    /// </para>
    /// </remarks>
    public static class FrameTimingReader
    {
        private static readonly FrameTiming[] Buffer = new FrameTiming[1];

        private static int _capturedFrame = -1;
        private static FrameTimingSample _latest;

        public static FrameTimingSample GetLatest()
        {
            int frame = Time.frameCount;
            if (frame == _capturedFrame)
                return _latest;

            _capturedFrame = frame;
            FrameTimingManager.CaptureFrameTimings();
            _latest = FrameTimingManager.GetLatestTimings(1, Buffer) > 0
                ? FrameTimingSample.From(Buffer[0])
                : default;

            return _latest;
        }

        // Statics outlive a play session when domain reload is off, and a frame number left over from the last one
        // could hand back its sample.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _capturedFrame = -1;
            _latest = default;
        }
    }
}
