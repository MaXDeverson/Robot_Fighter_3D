using System;
using System.IO;
using Game.SaveSystem;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The saves are encrypted (<see cref="EncryptedStorage"/>), so they are read through here: each save file of a folder
/// is written out as its JSON, the file name being its key. A plain file is copied as it is. To change a save in the
/// editor, edit such a JSON and put it back into the save folder under its key: in the editor plain saves are read (and
/// encrypted again) whenever they turn up.
/// </summary>
internal static class SaveFilesMenu
{
    private const string Menu = "Tools/Saves/";
    private const string OutputFolderName = "Decrypted";

    [MenuItem(Menu + "Decrypt Editor Saves")]
    private static void DecryptEditorSaves()
    {
        DecryptFolder(Application.persistentDataPath, Path.Combine("Temp", "DecryptedSaves"));
    }

    /// <summary>For saves pulled from a phone: <c>adb pull /sdcard/Android/data/&lt;package&gt;/files &lt;folder&gt;</c>.</summary>
    [MenuItem(Menu + "Decrypt Save Folder...")]
    private static void DecryptChosenFolder()
    {
        string folder = EditorUtility.OpenFolderPanel("Folder with save files", Application.persistentDataPath, "");
        if (!string.IsNullOrEmpty(folder))
            DecryptFolder(folder, Path.Combine(folder, OutputFolderName));
    }

    [MenuItem(Menu + "Open Editor Save Folder")]
    private static void OpenEditorSaveFolder()
    {
        EditorUtility.RevealInFinder(Application.persistentDataPath);
    }

    private static void DecryptFolder(string folder, string output)
    {
        if (!Directory.Exists(folder))
        {
            Debug.LogWarning($"[Saves] No folder {folder}.");
            return;
        }

        var cipher = new SaveCipher(SaveEncryptionSecret.Bytes());
        Directory.CreateDirectory(output);
        int decrypted = 0, plain = 0, failed = 0;

        // Saves are the files right in the folder; subfolders belong to other modules and to Unity.
        foreach (string file in Directory.GetFiles(folder))
        {
            string key = Path.GetFileName(file);
            if (key.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                key = key.Substring(0, key.Length - 4);

            byte[] bytes = File.ReadAllBytes(file);
            string target = Path.Combine(output, Path.GetFileName(file) + ".json");
            try
            {
                if (SaveCipher.IsEncrypted(bytes))
                {
                    File.WriteAllBytes(target, cipher.Decrypt(key, bytes));
                    decrypted++;
                }
                else
                {
                    File.WriteAllBytes(target, bytes);
                    plain++;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Saves] {key}: {exception.Message}");
                failed++;
            }
        }

        Debug.Log($"[Saves] {decrypted} decrypted, {plain} plain (copied), {failed} unreadable: {Path.GetFullPath(output)}");
        EditorUtility.RevealInFinder(Path.GetFullPath(output));
    }
}
