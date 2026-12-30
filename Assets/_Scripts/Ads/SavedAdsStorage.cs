using Game.Ads;

/// <summary>Keeps the ad block of the ads module in the game's save files (<see cref="ModuleSaves"/>).</summary>
public sealed class SavedAdsStorage : IAdsStorage
{
    private const string Prefix = "Ads.";

    private readonly ModuleSaves _saves;

    public SavedAdsStorage(ModuleSaves saves)
    {
        _saves = saves;
    }

    public int GetInt(string key, int fallback = 0) => _saves.GetInt(Prefix + key, fallback);

    public void SetInt(string key, int value) => _saves.SetInt(Prefix + key, value);

    public string GetString(string key, string fallback = null) => _saves.GetString(Prefix + key, fallback);

    public void SetString(string key, string value) => _saves.SetString(Prefix + key, value);

    public void Delete(string key) => _saves.Delete(Prefix + key);

    public void Save() => _saves.Save();
}
