using System;
using System.IO;
using UnityEngine;

namespace Game.SaveSystem
{
    /// <summary>
    /// Keeps every save encrypted (<see cref="SaveCipher"/>) in another storage, and still reads the plain saves written
    /// before the game encrypted them. Such a save is encrypted the moment it is read — a save the game seldom writes
    /// again (the adaptive performance result, the settings) would otherwise stay plain and editable for good — and
    /// from then on <see cref="IPlainSaveGate"/> refuses a plain one under its key.
    /// </summary>
    /// <remarks>
    /// <see cref="Load"/> throws <see cref="InvalidDataException"/> for a save it refuses (changed, made with another
    /// secret, or plain where the gate is closed); <see cref="SaveManager.Load{T}"/> logs it and starts that save over.
    /// </remarks>
    public sealed class EncryptedStorage : IDataStorage
    {
        private readonly IDataStorage _inner;
        private readonly SaveCipher _cipher;
        private readonly IPlainSaveGate _plainSaves;

        public EncryptedStorage(IDataStorage inner, SaveCipher cipher, IPlainSaveGate plainSaves)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _cipher = cipher ?? throw new ArgumentNullException(nameof(cipher));
            _plainSaves = plainSaves ?? throw new ArgumentNullException(nameof(plainSaves));
        }

        public void Save(string key, byte[] data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            _inner.Save(key, _cipher.Encrypt(key, data));
            _plainSaves.Close(key);
        }

        public byte[] Load(string key)
        {
            byte[] stored = _inner.Load(key);

            // Nothing saved, or an empty file: SaveManager tells those apart itself.
            if (stored == null || stored.Length == 0)
                return stored;

            if (SaveCipher.IsEncrypted(stored))
                return _cipher.Decrypt(key, stored);

            if (!_plainSaves.Accepts(key))
            {
                throw new InvalidDataException($"The save \"{key}\" is plain, but this device keeps it encrypted already: " +
                                               "the file was replaced by hand.");
            }

            EncryptPlainSave(key, stored);
            return stored;
        }

        public void Delete(string key)
        {
            _inner.Delete(key);
        }

        /// <summary>
        /// Writes the plain save back encrypted, byte for byte the same content. A failed write must not cost the save:
        /// it stays plain, is still read this time, and the next save encrypts it.
        /// </summary>
        private void EncryptPlainSave(string key, byte[] plain)
        {
            try
            {
                Save(key, plain);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[SaveManager] The old plain save \"{key}\" could not be encrypted yet and stays plain " +
                                 $"until the next save: {exception.Message}");
            }
        }
    }
}
