using UnityEngine;

namespace Game.SaveSystem
{
    /// <summary>
    /// Remembers the closed keys in PlayerPrefs, away from the save files. On Android the saves lie in the app's
    /// external folder (<c>Android/data/&lt;package&gt;/files</c>), which a file manager or adb reaches, while PlayerPrefs
    /// live in the app's private storage: whoever swaps a save file cannot reopen the gate along with it.
    /// </summary>
    /// <remarks>
    /// Resetting the game (<c>PlayerPrefs.DeleteAll</c>) reopens every key, which does no harm: the saves go with it.
    /// PlayerPrefs reach the disk when the app is paused or quits; a kill before that loses only the mark of a save
    /// that is encrypted already, and the next save sets it again.
    /// </remarks>
    public sealed class PlayerPrefsPlainSaveGate : IPlainSaveGate
    {
        public const string KeyPrefix = "SaveSystem.Encrypted.";

        public bool Accepts(string key)
        {
            return PlayerPrefs.GetInt(KeyPrefix + key, 0) == 0;
        }

        public void Close(string key)
        {
            string prefsKey = KeyPrefix + key;
            if (PlayerPrefs.GetInt(prefsKey, 0) == 0)
                PlayerPrefs.SetInt(prefsKey, 1);
        }
    }
}
