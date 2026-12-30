using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.SaveSystem
{
    /// <summary>
    /// Saves and loads <see cref="ISavableData"/> by type: each type goes through the serializer to the storage under
    /// the key it was registered with. The module knows none of the game's data — the game registers its types with
    /// <see cref="Register{T}"/> once, at boot, before the first Save or Load.
    /// </summary>
    public class SaveManager
    {
        private readonly IDataSerializer _serializer;
        private readonly IDataStorage _storage;
        private readonly Dictionary<Type, string> _keys = new Dictionary<Type, string>();

        public SaveManager(IDataSerializer serializer, IDataStorage storage)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        /// <summary>
        /// Saves <typeparamref name="T"/> under <paramref name="key"/>. The storage names the save by the key (the file
        /// name for <see cref="FileStorage"/>), so a renamed key loses every player's save of that type.
        /// </summary>
        public void Register<T>(string key) where T : ISavableData
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("A save key cannot be empty.", nameof(key));
            if (_keys.TryGetValue(typeof(T), out string registered))
                throw new InvalidOperationException($"{typeof(T)} is already saved under \"{registered}\".");
            if (_keys.ContainsValue(key))
                throw new InvalidOperationException($"The save key \"{key}\" is already taken by another type.");

            _keys.Add(typeof(T), key);
        }

        public void Save<T>(T data) where T : ISavableData
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            _storage.Save(KeyOf<T>(), _serializer.Serialize(data));
        }

        /// <returns>The saved data; default when nothing is saved yet or the save cannot be read.</returns>
        public T Load<T>() where T : ISavableData
        {
            string key = KeyOf<T>();

            byte[] bytes;
            try
            {
                bytes = _storage.Load(key);
            }
            catch (InvalidDataException exception)
            {
                // A save the storage refuses (EncryptedStorage: changed by hand, or a plain one where it keeps them
                // encrypted) is a damaged one. Any other failure — the disk not there — still throws: starting over
                // would overwrite a save that is fine.
                return Unreadable<T>(key, exception.Message);
            }

            if (bytes == null)
                return default;
            if (bytes.Length == 0)
                return Unreadable<T>(key, "the save is empty");

            try
            {
                return _serializer.Deserialize<T>(bytes);
            }
            catch (Exception exception)
            {
                return Unreadable<T>(key, exception.ToString());
            }
        }

        /// <summary>Deletes the save of <typeparamref name="T"/>; nothing happens when there is none.</summary>
        public void Delete<T>() where T : ISavableData
        {
            _storage.Delete(KeyOf<T>());
        }

        /// <summary>Deletes the saves of every registered type. Nothing else in the storage is touched.</summary>
        public void RemoveAll()
        {
            foreach (string key in _keys.Values)
                _storage.Delete(key);
        }

        private string KeyOf<T>() where T : ISavableData
        {
            if (_keys.TryGetValue(typeof(T), out string key))
                return key;

            throw new InvalidOperationException(
                $"{typeof(T)} has no save key: register it with SaveManager.Register<{typeof(T).Name}>(key) at boot.");
        }

        private static T Unreadable<T>(string key, string reason)
        {
            // A damaged save must not stop the game from starting: the caller starts over as on the first launch, and
            // its next Save replaces the damaged one.
            Debug.LogError($"[SaveManager] The save \"{key}\" cannot be read and is ignored: {reason}");
            return default;
        }
    }
}
