using Game.Ads;

/// <summary>
/// Tells the ads module how far the player has got: the furthest mission open, whichever one is being played. Every type
/// of ad waits for its level in <c>AdsConfig</c>; the loading ad starts later than the others, so a new player never opens
/// the game on an ad.
/// </summary>
/// <remarks>
/// Winning a mission opens the next one at once, with the results still on the screen. It counts from the start of the next
/// mission played: ads "from mission 3" must not come up on the way out of mission 2, where the game asks for a rating.
/// </remarks>
public sealed class GameAdsLevelSource : IAdsLevelSource
{
    private readonly PlayerProgress _progress;

    // The level the mission being played was started with; 0 before the first one since the launch.
    private int _levelAtMissionStart;

    public GameAdsLevelSource(PlayerProgress progress)
    {
        _progress = progress;
    }

    public int ReachedLevel => _levelAtMissionStart > 0 ? _levelAtMissionStart : FurthestLevel;

    private int FurthestLevel => _progress.FurthestOpenLevel + 1;

    /// <summary>A mission starts, new or replayed: everything opened before it counts from now on.</summary>
    public void OnMissionStarted()
    {
        _levelAtMissionStart = FurthestLevel;
    }
}
