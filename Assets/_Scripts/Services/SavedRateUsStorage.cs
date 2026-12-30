using Game.RateUs;

/// <summary>Keeps whether the player has rated the game in the game's save files (<see cref="ModuleSaves"/>).</summary>
public sealed class SavedRateUsStorage : IRateUsStorage
{
    private const string RatedKey = "RateUs.Rated";

    private readonly ModuleSaves _saves;

    public SavedRateUsStorage(ModuleSaves saves)
    {
        _saves = saves;
    }

    public bool HasRated => _saves.GetInt(RatedKey, 0) == 1;

    public void SetRated()
    {
        _saves.SetInt(RatedKey, 1);
        // Saved at once: the store's sheet may be the last thing the player sees before closing the game.
        _saves.Save();
    }
}
