using Game.Analytics;

/// <summary>
/// Keeps the consent answer and the counters of the analytics module in the game's save files (<see cref="ModuleSaves"/>).
/// </summary>
public sealed class SavedAnalyticsStorage : IAnalyticsStorage
{
    private const string Prefix = "Analytics.";

    private readonly ModuleSaves _saves;

    public SavedAnalyticsStorage(ModuleSaves saves)
    {
        _saves = saves;
    }

    public int GetInt(string key, int fallback = 0) => _saves.GetInt(Prefix + key, fallback);

    public void SetInt(string key, int value) => _saves.SetInt(Prefix + key, value);

    public void Delete(string key) => _saves.Delete(Prefix + key);

    public void Save() => _saves.Save();
}
