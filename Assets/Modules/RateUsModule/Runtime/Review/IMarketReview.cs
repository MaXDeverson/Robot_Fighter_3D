using System;

namespace Game.RateUs
{
    /// <summary>
    /// The store's own review window — Google Play's in-app review today. <see cref="RateUsManager"/> talks to the
    /// store only through this, so another store needs only another implementation.
    /// </summary>
    /// <remarks>Both calls answer on the main thread, exactly once.</remarks>
    public interface IMarketReview
    {
        /// <summary>
        /// Gets the review window ready ahead of time, so it opens at once when the player presses Rate.
        /// </summary>
        /// <param name="onPrepared">
        /// Whether the store can show its window: false where there is no store on the device or it failed to answer.
        /// </param>
        void Prepare(Action<bool> onPrepared);

        /// <summary>Opens the store's review window, preparing it first if needed.</summary>
        /// <param name="onCompleted">
        /// Called when the window is gone; false when it failed to open. True does not mean the player rated: the store
        /// tells no one, and may show nothing at all when it has asked this player too often.
        /// </param>
        void Launch(Action<bool> onCompleted);
    }
}
