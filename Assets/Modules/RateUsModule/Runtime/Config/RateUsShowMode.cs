namespace Game.RateUs
{
    /// <summary>When the game asks the player for a rating by itself: <see cref="RateUsConfig.ShowMode"/>.</summary>
    public enum RateUsShowMode
    {
        /// <summary>Once the player has played <see cref="RateUsConfig.ShowAfterSeconds"/> in a launch.</summary>
        AfterPlayTime = 0,

        /// <summary>
        /// At a moment the game reports (<see cref="IRateUsService.TryShowAtMoment"/>), once the player has reached
        /// <see cref="RateUsConfig.ShowFromLevel"/>. No timer: without such a moment it never asks.
        /// </summary>
        AtMomentFromLevel = 1,
    }
}
