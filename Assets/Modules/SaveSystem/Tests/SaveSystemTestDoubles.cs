using System;
using System.Collections.Generic;

namespace Game.SaveSystem.Tests
{
    public class TestData : ISavableData
    {
        public int Value;
        public List<TestEntry> Entries = new List<TestEntry>();
    }

    [Serializable]
    public class TestEntry
    {
        public string Id;
    }

    public class OtherTestData : ISavableData
    {
        public bool Flag;
    }

    public class UnregisteredTestData : ISavableData
    {
    }

    /// <summary>Keeps the saves in a dictionary, so a test sees exactly what reached the storage.</summary>
    public sealed class MemoryStorage : IDataStorage
    {
        public readonly Dictionary<string, byte[]> Saves = new Dictionary<string, byte[]>();

        public void Save(string key, byte[] data) => Saves[key] = data;

        public byte[] Load(string key) => Saves.TryGetValue(key, out byte[] data) ? data : null;

        public void Delete(string key) => Saves.Remove(key);
    }

    /// <summary>Keeps the closed keys in a set, like PlayerPrefs would, without touching the editor's PlayerPrefs.</summary>
    public sealed class MemoryPlainSaveGate : IPlainSaveGate
    {
        public readonly HashSet<string> Closed = new HashSet<string>();

        public bool Accepts(string key) => !Closed.Contains(key);

        public void Close(string key) => Closed.Add(key);
    }

    /// <summary>A storage whose every read throws the given exception.</summary>
    public sealed class ThrowingStorage : IDataStorage
    {
        private readonly Exception _exception;

        public ThrowingStorage(Exception exception) => _exception = exception;

        public void Save(string key, byte[] data) { }

        public byte[] Load(string key) => throw _exception;

        public void Delete(string key) { }
    }

    /// <summary>A storage whose writes fail, like a full disk, while it still reads what it has.</summary>
    public sealed class ReadOnlyStorage : IDataStorage
    {
        public readonly MemoryStorage Inner = new MemoryStorage();

        public void Save(string key, byte[] data) => throw new System.IO.IOException("Disk full");

        public byte[] Load(string key) => Inner.Load(key);

        public void Delete(string key) => Inner.Delete(key);
    }
}
