namespace Game.SaveSystem
{
    /// <summary>Where the serialized saves live, each under its key from <see cref="SaveManager.Register{T}"/>.</summary>
    public interface IDataStorage
    {
        void Save(string key, byte[] data);

        /// <returns>The saved bytes, or null when nothing is saved under the key.</returns>
        /// <exception cref="System.IO.InvalidDataException">
        /// A save the storage refuses to hand out; <see cref="SaveManager.Load{T}"/> treats it as damaged.
        /// </exception>
        byte[] Load(string key);

        /// <summary>Deletes the save under the key; does nothing when there is none.</summary>
        void Delete(string key);
    }
}
