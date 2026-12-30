namespace Game.SaveSystem
{
    /// <summary>
    /// Whether a plain save — one written before the saves were encrypted — may still be read under a key. A player
    /// who updates the game has such saves, and <see cref="EncryptedStorage"/> encrypts each one as soon as it is read;
    /// from then on the gate is closed for that key, so a plain file put in its place later, to edit the save by hand,
    /// is refused.
    /// </summary>
    public interface IPlainSaveGate
    {
        bool Accepts(string key);

        /// <summary>The save under the key is encrypted on this device now: plain ones are no longer accepted for it.</summary>
        void Close(string key);
    }
}
