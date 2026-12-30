using Game.RateUs;

/// <summary>
/// Tells the rate us module the player's level: the number of the mission being played, from 1. The game asks for a
/// rating when a mission is won, from Show From Level in <c>RateUsConfig</c> on.
/// </summary>
public sealed class MissionRateUsLevelSource : IRateUsLevelSource
{
    public int Level => General.CurrentLevel + 1;
}
