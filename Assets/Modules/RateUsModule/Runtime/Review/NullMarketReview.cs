using System;

namespace Game.RateUs
{
    /// <summary>A platform without a store review: never ready, so the window never asks for a rating there.</summary>
    internal sealed class NullMarketReview : IMarketReview
    {
        public void Prepare(Action<bool> onPrepared)
        {
            onPrepared?.Invoke(false);
        }

        public void Launch(Action<bool> onCompleted)
        {
            onCompleted?.Invoke(false);
        }
    }
}
