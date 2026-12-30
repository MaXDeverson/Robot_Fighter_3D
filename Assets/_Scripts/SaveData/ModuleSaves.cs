using System.Globalization;
using Game.SaveSystem;

/// <summary>
/// Numbers and texts by key in one save file, for the modules that keep only a flag or two between launches: each gets a
/// storage of its own on top of this (<c>SavedAdsStorage</c>, <c>SavedAnalyticsStorage</c>, <c>SavedRateUsStorage</c>).
/// </summary>
/// <remarks>Loaded as it is built: the modules read their values while the project context is being built.</remarks>
public sealed class ModuleSaves
{
    private readonly SaveManager _saves;
    private readonly ModulesData _data;
    private bool _isDirty;

    public ModuleSaves(SaveManager saves, LegacySaves legacy)
    {
        _saves = saves;
        _data = saves.Load<ModulesData>();
        if (_data == null)
        {
            _data = legacy.ReadModules();
            _isDirty = _data != null;
        }

        if (_data == null)
            _data = new ModulesData();
        if (_data.Entries == null)
            _data.Entries = new System.Collections.Generic.List<ModulesData.Entry>();
        Save();
    }

    public int GetInt(string key, int fallback)
    {
        return int.TryParse(GetString(key, null), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? value
            : fallback;
    }

    public void SetInt(string key, int value)
    {
        SetString(key, value.ToString(CultureInfo.InvariantCulture));
    }

    public string GetString(string key, string fallback)
    {
        ModulesData.Entry entry = Find(key);
        return entry != null ? entry.Value : fallback;
    }

    public void SetString(string key, string value)
    {
        ModulesData.Entry entry = Find(key);
        if (entry == null)
        {
            entry = new ModulesData.Entry { Key = key };
            _data.Entries.Add(entry);
        }
        else if (entry.Value == value)
        {
            return;
        }

        entry.Value = value;
        _isDirty = true;
    }

    public void Delete(string key)
    {
        if (_data.Entries.RemoveAll(entry => entry.Key == key) > 0)
            _isDirty = true;
    }

    /// <summary>Writes the changes, if there are any.</summary>
    public void Save()
    {
        if (_isDirty)
            _isDirty = !_saves.TrySave(_data);
    }

    private ModulesData.Entry Find(string key)
    {
        return _data.Entries.Find(entry => entry.Key == key);
    }
}
