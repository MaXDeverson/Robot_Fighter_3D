using System;
using System.Collections.Generic;
using Game.SaveSystem;

/// <summary>
/// The few values the ads, the analytics and the rate us modules keep between launches, each under its key. Read and
/// changed through <see cref="ModuleSaves"/>.
/// </summary>
public class ModulesData : ISavableData
{
    public List<Entry> Entries = new List<Entry>();

    [Serializable]
    public class Entry
    {
        public string Key;

        /// <summary>A number is written invariantly.</summary>
        public string Value;
    }
}
