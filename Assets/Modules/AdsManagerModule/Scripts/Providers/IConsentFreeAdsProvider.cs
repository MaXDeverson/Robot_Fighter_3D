namespace Game.Ads
{
    /// <summary>
    /// A provider that may show its ads before the player's privacy choices allow ads: it loads nothing and sends nothing
    /// anywhere, like the offline stand-in. The manager skips the consent gate while <see cref="WorksWithoutConsent"/> is
    /// true, but still does not call <see cref="IAdsProvider.Initialize"/> before consent.
    /// </summary>
    internal interface IConsentFreeAdsProvider
    {
        /// <summary>Whether the ads shown right now need no consent.</summary>
        bool WorksWithoutConsent { get; }
    }
}
