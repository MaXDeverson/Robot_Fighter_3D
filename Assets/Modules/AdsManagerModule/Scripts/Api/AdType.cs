namespace Game.Ads
{
    /// <summary>The kinds of ad the module shows.</summary>
    public enum AdType
    {
        /// <summary>A strip at the edge of the screen that stays up while the game goes on.</summary>
        Banner = 0,

        /// <summary>A full screen ad the game shows at a natural break — after a loss, between levels.</summary>
        Interstitial = 1,

        /// <summary>A full screen ad the player chooses to watch for a reward.</summary>
        Rewarded = 2,

        /// <summary>
        /// A full screen ad on the loading screen as the game starts (AdMob's app open ad). Shown once per launch, from
        /// its own level on.
        /// </summary>
        LoadingAd = 3,
    }
}
