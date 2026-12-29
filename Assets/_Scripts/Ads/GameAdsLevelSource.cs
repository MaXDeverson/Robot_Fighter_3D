using Game.Ads;
using UnityEngine;

/// <summary>
/// Tells the ads module how far the player has got: the furthest mission open. Every type of ad waits for its level in
/// <c>AdsConfig</c>; the loading ad starts later than the others, so a new player never opens the game on an ad.
/// </summary>
public sealed class GameAdsLevelSource : IAdsLevelSource
{
    private const string UnlockedLevelsKey = "UnlockedLevels";

    // The saved number is the index of the furthest open mission, 0 for the first.
    public int ReachedLevel => Mathf.Max(0, PlayerPrefs.GetInt(UnlockedLevelsKey)) + 1;
}
