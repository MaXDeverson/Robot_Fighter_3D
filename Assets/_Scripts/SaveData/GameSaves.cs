using Game.SaveSystem;
using UnityEngine;

/// <summary>
/// Builds the game's <see cref="SaveManager"/>: one encrypted file per type of data in
/// <c>Application.persistentDataPath</c>.
/// </summary>
/// <remarks>
/// The files of the device can be read at once, so the saves are ready as soon as <c>BootInstaller</c> has made this: the
/// ads and the analytics modules read theirs while the project context is still being built.
/// </remarks>
public static class GameSaves
{
    public static SaveManager Create()
    {
        // The game never wrote plain files, so a build refuses them: someone put one there to edit the save. The editor
        // reads them, so a save can be edited by hand (Tools > Saves > Decrypt shows them as JSON).
        IPlainSaveGate plainSaves = Application.isEditor ? (IPlainSaveGate)new OpenPlainSaveGate() : new ClosedPlainSaveGate();

        return Create(new EncryptedStorage(
            new FileStorage(Application.persistentDataPath),
            new SaveCipher(SaveEncryptionSecret.Bytes()),
            plainSaves));
    }

    /// <summary>
    /// The same data types on another storage. A key is the file name on the players' devices: never rename one, give a
    /// new type a new key.
    /// </summary>
    internal static SaveManager Create(IDataStorage storage)
    {
        var saves = new SaveManager(new JsonUtilitySerializer(), storage);
        saves.Register<PlayerProgressData>("player_progress_data");
        saves.Register<SettingsData>("settings_data");
        saves.Register<AdaptivePerformanceData>("adaptive_performance_data");
        saves.Register<ModulesData>("modules_data");
        return saves;
    }

    /// <summary>
    /// Forgets everything, the progress left in PlayerPrefs by the versions before included: it would be brought back
    /// otherwise.
    /// </summary>
    public static void DeleteAll(SaveManager saves)
    {
        saves.RemoveAll();
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    private sealed class ClosedPlainSaveGate : IPlainSaveGate
    {
        public bool Accepts(string key) => false;

        public void Close(string key)
        {
        }
    }
}
