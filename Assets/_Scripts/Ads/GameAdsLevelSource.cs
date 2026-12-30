using Game.Ads;

/// <summary>
/// Tells the ads module how far the player has got: the furthest mission open. Every type of ad waits for its level in
/// <c>AdsConfig</c>; the loading ad starts later than the others, so a new player never opens the game on an ad.
/// </summary>
public sealed class GameAdsLevelSource : IAdsLevelSource
{
    private readonly PlayerProgress _progress;

    public GameAdsLevelSource(PlayerProgress progress)
    {
        _progress = progress;
    }

    public int ReachedLevel
    {
        get
        {
            int furthestOpen = _progress.FurthestOpenLevel;

            // Winning a mission opens the next one at once, with the results still on the screen. That one counts only
            // when it is played: ads "from mission 3" must not come up on the way out of mission 2, where the game
            // asks for a rating.
            bool isNextNotPlayed = furthestOpen == General.CurrentLevel + 1;
            return isNextNotPlayed ? furthestOpen : furthestOpen + 1;
        }
    }
}
