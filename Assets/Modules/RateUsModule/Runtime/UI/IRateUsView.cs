using System;

namespace Game.RateUs
{
    /// <summary>The window that asks for a rating, as <see cref="RateUsManager"/> sees it.</summary>
    internal interface IRateUsView
    {
        /// <summary>From <see cref="Open"/> until the player answers.</summary>
        bool IsOpen { get; }

        /// <summary>Shows the window. Exactly one of the callbacks comes, once, when the player presses its button.</summary>
        void Open(Action onRate, Action onNotNow);

        /// <summary>Hides the window; it plays its way out.</summary>
        void Close();
    }
}
