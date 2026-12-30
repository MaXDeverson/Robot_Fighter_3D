using System;

namespace Game.RateUs
{
    /// <summary>
    /// Asks the player for a rating: the game's own window first, then the store's review window if they press Rate —
    /// or, with <see cref="RateUsConfig.ShowRateUsUIOffer"/> off, the store's review window alone. It asks when
    /// <see cref="RateUsConfig"/> says: by itself after a time played, or at the moments game code reports through
    /// <see cref="TryShowAtMoment"/>. Otherwise game code needs this only to look or to ask sooner.
    /// </summary>
    public interface IRateUsService
    {
        /// <summary>The game's window waits for an answer, or the store's review window is opening or open.</summary>
        bool IsOpen { get; }

        /// <summary>
        /// The store's review window has opened without an error, now or in an earlier launch. The game no longer asks
        /// by itself.
        /// </summary>
        bool HasRated { get; }

        /// <summary>
        /// The player has pressed Rate in the game's window, once that window has closed. The argument is whether it
        /// was pressed online: only then is the store's window opened; offline it counts like "Not now". Never raised
        /// with <see cref="RateUsConfig.ShowRateUsUIOffer"/> off, where there is no game's window.
        /// </summary>
        event Action<bool> RatePressed;

        /// <summary>
        /// The store's review window has opened without an error, and <see cref="HasRated"/> has just become true. The
        /// store never says whether the player rated, so this is all there is. The argument is whether the player
        /// pressed Rate in the game's window to get there: false with <see cref="RateUsConfig.ShowRateUsUIOffer"/> off,
        /// where the store's window opened by itself.
        /// </summary>
        event Action<bool> Rated;

        /// <summary>
        /// The player has been asked: the game's window has come up, or, with
        /// <see cref="RateUsConfig.ShowRateUsUIOffer"/> off, the store's review window has opened without an error
        /// (then right before <see cref="Rated"/>, with false). Once an ask; the store's window behind Rate does not
        /// raise it.
        /// </summary>
        event Action WindowShown;

        /// <summary>
        /// Asks now, whatever the time played or the level. Does nothing while a window is up or offline, and shows
        /// nothing where the store cannot show its review window.
        /// </summary>
        void Show();

        /// <summary>
        /// The game has come to a moment it may ask at, such as the player finishing something. With
        /// <see cref="RateUsConfig.ShowMode"/> on <see cref="RateUsShowMode.AtMomentFromLevel"/> it asks now, as
        /// <see cref="Show"/> does, once the player has reached <see cref="RateUsConfig.ShowFromLevel"/>; true when it
        /// began to. False, and nothing done, in the other mode, below the level, once asked in this launch, once rated,
        /// while a window is up and offline: then a later moment asks.
        /// </summary>
        bool TryShowAtMoment();
    }
}
