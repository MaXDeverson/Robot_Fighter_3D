using NUnit.Framework;

namespace Game.Ads.Tests
{
    /// <summary>The pulse of the offline banner's timer.</summary>
    internal sealed class OfflineAdsProviderTests
    {
        private const float Peak = 1.2f;
        private const float Duration = 0.4f;

        [TestCase(40f)]
        [TestCase(39f)]
        [TestCase(0f)]
        [TestCase(-0.5f)]
        public void Pulse_WhenTheNumberChanges_StartsFromTheNormalSize(float secondsLeft)
        {
            Assert.That(Scale(secondsLeft), Is.EqualTo(1f).Within(0.001f));
        }

        [TestCase(39.9f)]
        [TestCase(20.9f)]
        [TestCase(0.9f)]
        public void Pulse_AQuarterIn_IsAtItsPeakEverySecond(float secondsLeft)
        {
            Assert.That(Scale(secondsLeft), Is.EqualTo(Peak).Within(0.001f));
        }

        [TestCase(39.6f)]
        [TestCase(39.3f)]
        [TestCase(39.01f)]
        public void Pulse_AfterItsDuration_StandsStill(float secondsLeft)
        {
            Assert.That(Scale(secondsLeft), Is.EqualTo(1f).Within(0.001f));
        }

        private static float Scale(float secondsLeft)
        {
            return OfflineAdsProvider.PulseScale(secondsLeft, Peak, Duration);
        }
    }
}
