using System.Collections.Generic;
using System.IO;
using Game.SaveSystem;

/// <summary>Keeps the saves in memory, so the tests never touch the saves of the editor.</summary>
internal sealed class MemoryStorage : IDataStorage
{
    public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
    public int SaveCount;
    public bool IsDiskFull;

    public void Save(string key, byte[] data)
    {
        if (IsDiskFull)
            throw new IOException("Disk full");

        Files[key] = data;
        SaveCount++;
    }

    public byte[] Load(string key) => Files.TryGetValue(key, out byte[] data) ? data : null;

    public void Delete(string key) => Files.Remove(key);
}

/// <summary>Stands in for PlayerPrefs of a player of an earlier version.</summary>
internal sealed class FakePrefs : LegacySaves.IPrefs
{
    private readonly Dictionary<string, object> _values = new Dictionary<string, object>();

    public object this[string key]
    {
        set => _values[key] = value;
    }

    public bool HasKey(string key) => _values.ContainsKey(key);
    public int GetInt(string key) => _values.TryGetValue(key, out object value) ? (int)value : 0;
    public float GetFloat(string key) => _values.TryGetValue(key, out object value) ? (float)value : 0f;
    public string GetString(string key) => _values.TryGetValue(key, out object value) ? (string)value : "";

    /// <summary>What the menu of the old versions wrote on the first launch.</summary>
    public static FakePrefs FirstLaunch()
    {
        return new FakePrefs
        {
            ["FirstTime"] = 1, ["Volume"] = 1f, ["Music"] = 1f,
            ["jetPrice_01"] = 7000, ["jetPrice_02"] = 13500, ["jetPrice_03"] = 16000, ["jetPrice_04"] = 20000,
        };
    }
}
