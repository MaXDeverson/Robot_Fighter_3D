using System;

namespace Game.RateUs.Tests
{
    internal sealed class FakeMarketReview : IMarketReview
    {
        /// <summary>What <see cref="Prepare"/> answers; null keeps the answer until <see cref="AnswerPrepare"/>.</summary>
        public bool? PrepareResult = true;

        /// <summary>What <see cref="Launch"/> answers; null keeps the answer until <see cref="AnswerLaunch"/>.</summary>
        public bool? LaunchResult = true;

        public int PrepareCalls;
        public int LaunchCalls;

        private Action<bool> _pendingPrepare;
        private Action<bool> _pendingLaunch;

        public void Prepare(Action<bool> onPrepared)
        {
            PrepareCalls++;
            if (PrepareResult.HasValue)
                onPrepared?.Invoke(PrepareResult.Value);
            else
                _pendingPrepare = onPrepared;
        }

        public void Launch(Action<bool> onCompleted)
        {
            LaunchCalls++;
            if (LaunchResult.HasValue)
                onCompleted?.Invoke(LaunchResult.Value);
            else
                _pendingLaunch = onCompleted;
        }

        public void AnswerPrepare(bool isReady)
        {
            Action<bool> pending = _pendingPrepare;
            _pendingPrepare = null;
            pending?.Invoke(isReady);
        }

        public void AnswerLaunch(bool isLaunched)
        {
            Action<bool> pending = _pendingLaunch;
            _pendingLaunch = null;
            pending?.Invoke(isLaunched);
        }
    }

    internal sealed class FakeRateUsStorage : IRateUsStorage
    {
        public bool HasRated { get; set; }

        public void SetRated()
        {
            HasRated = true;
        }
    }

    internal sealed class FakeRateUsNetwork : IRateUsNetwork
    {
        public bool IsOnline { get; set; } = true;
    }

    internal sealed class FakeRateUsLevelSource : IRateUsLevelSource
    {
        public int Level { get; set; } = 1;
    }

    internal sealed class FakeRateUsView : IRateUsView
    {
        public int OpenCalls;
        public int CloseCalls;

        private Action _onRate;
        private Action _onNotNow;

        public bool IsOpen { get; private set; }

        public void Open(Action onRate, Action onNotNow)
        {
            OpenCalls++;
            IsOpen = true;
            _onRate = onRate;
            _onNotNow = onNotNow;
        }

        public void Close()
        {
            CloseCalls++;
            IsOpen = false;
        }

        public void PressRate()
        {
            _onRate?.Invoke();
        }

        public void PressNotNow()
        {
            _onNotNow?.Invoke();
        }
    }
}
