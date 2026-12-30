namespace Game.SaveSystem
{
    /// <summary>
    /// Turns save data into bytes and back. <see cref="Deserialize{T}"/> may throw on damaged bytes:
    /// <see cref="SaveManager"/> catches it.
    /// </summary>
    public interface IDataSerializer
    {
        byte[] Serialize<T>(T data) where T : ISavableData;
        T Deserialize<T>(byte[] data) where T : ISavableData;
    }
}
