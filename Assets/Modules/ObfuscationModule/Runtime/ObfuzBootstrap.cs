using Obfuz;
using Obfuz.EncryptionVM;
using UnityEngine;

namespace Game.Obfuscation
{
    /// <summary>
    /// Gives Obfuz the key its encrypted constants are decrypted with, before any obfuscated code runs. Without the key
    /// every encrypted constant in a build throws, and the type that holds it stays broken for the whole session.
    /// </summary>
    /// <remarks>
    /// Runs at <c>SubsystemRegistration</c>, Unity's earliest phase, so the key is set before the project's own
    /// <c>SubsystemRegistration</c> methods too. Even that is too late for Player Settings → Preloaded Assets: Unity
    /// loads them before any <c>RuntimeInitializeOnLoadMethod</c>, so none of them may hold obfuscated scripts — the
    /// build checks it.
    /// </remarks>
    internal static class ObfuzBootstrap
    {
        /// <summary>
        /// The key's path under a Resources folder. Obfuz → GenerateSecretKeyFile writes it to the
        /// <c>Static Secret Key Output Path</c> of Project Settings → Obfuz; the build checks the two agree.
        /// </summary>
        internal const string StaticSecretKeyResource = "Obfuz/defaultStaticSecretKey";

        // Must not be obfuscated itself: decrypting anything here would need the key it is about to set.
        [ObfuzIgnore]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SetUpStaticSecretKey()
        {
            var key = Resources.Load<TextAsset>(StaticSecretKeyResource);
            if (key == null)
            {
                Debug.LogError($"[Obfuscation] No Resources/{StaticSecretKeyResource}.bytes — obfuscated code cannot decrypt its constants.");
                return;
            }

            EncryptionService<DefaultStaticEncryptionScope>.Encryptor = new GeneratedEncryptionVirtualMachine(key.bytes);
            Resources.UnloadAsset(key);
        }
    }
}
