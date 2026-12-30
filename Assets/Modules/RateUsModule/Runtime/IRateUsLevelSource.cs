namespace Game.RateUs
{
    /// <summary>
    /// The player's level, which <see cref="RateUsShowMode.AtMomentFromLevel"/> waits for.
    /// </summary>
    /// <remarks>
    /// The one thing the module asks of the game. The level lives in the game's own code, which the module does not
    /// reference, so the game implements this and hands it to <see cref="RateUsManager.SetLevelSource"/>. Without one the
    /// mode never asks, but for a <see cref="RateUsConfig.ShowFromLevel"/> of 1, and says so.
    /// </remarks>
    public interface IRateUsLevelSource
    {
        /// <summary>The player's level as the player sees it, from 1.</summary>
        int Level { get; }
    }
}
