using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Obfuz.EncryptionVM;
using Obfuz.Settings;
using Obfuz.Utils;
using UnityEditor;
using UnityEditor.Compilation;

namespace Game.Obfuscation
{
    /// <summary>
    /// Checks before an obfuscated build. Each one catches a setup mistake that would otherwise show only on a device:
    /// a key the game cannot decrypt with, a protection of this module switched off, an assembly nobody decided on, an
    /// obfuscated script loaded before the key.
    /// </summary>
    internal static class ObfuscationPreflight
    {
        private const string ObfuzRuntimeAssembly = "Obfuz.Runtime";

        // Obfuz's own defaults: with them the key and the encryption VM are the same as in every project that kept them.
        private const string DefaultStaticSecretKey = "Code Philosophy-Static";
        private const string DefaultVmSecretKey = "Obfuz";

        /// <summary>The scripts that are in no assembly definition.</summary>
        private const string DefaultAssembly = "Assembly-CSharp";

        /// <summary>
        /// Our code: every player assembly whose .asmdef lies
        /// here must be obfuscated, or a new module ships readable.
        /// </summary>
        private static readonly string[] GameFolders = { "Assets/Modules/", "Assets/_Scripts/" };

        /// <summary>Third-party code that happens to sit in <see cref="GameFolders"/>: left as it is, like the plugins.</summary>
        internal static readonly string[] ThirdPartyInGameFolders = { };

        /// <summary>Everything wrong with the setup, as messages; empty when the build can go.</summary>
        public static List<string> Check(ObfuzSettings settings)
        {
            var errors = new List<string>();

            if (settings.secretSettings.defaultStaticSecretKey == DefaultStaticSecretKey ||
                settings.encryptionVMSettings.codeGenerationSecretKey == DefaultVmSecretKey)
            {
                errors.Add("Project Settings → Obfuz still has Obfuz's default secret keys. Set your own in Secret " +
                           "Settings and Encryption VM Settings, then run Obfuz → GenerateEncryptionVM and " +
                           "Obfuz → GenerateSecretKeyFile.");
            }

            CheckStaticKeyFile(settings.secretSettings, errors);
            CheckRenameProtection(settings.symbolObfusSettings, errors);
            CheckObfuscatedAssemblies(settings, errors);
            CheckPassRules(settings, errors);
            CheckPreloadedAssets(settings, errors);
            return errors;
        }

        /// <summary>
        /// Player assemblies of ours (<see cref="DefaultAssembly"/> and those whose .asmdef lies in
        /// <see cref="GameFolders"/>, but for <see cref="ThirdPartyInGameFolders"/>) that are not obfuscated, sorted.
        /// </summary>
        /// <param name="playerAssemblies">Every player assembly: its name and its .asmdef path (null when it has none).</param>
        public static List<string> GameAssembliesNotObfuscated(
            IEnumerable<KeyValuePair<string, string>> playerAssemblies, IEnumerable<string> obfuscatedAssemblies)
        {
            var obfuscated = new HashSet<string>(obfuscatedAssemblies);
            return playerAssemblies
                .Where(assembly => IsGameAssembly(assembly.Key, assembly.Value) && !obfuscated.Contains(assembly.Key))
                .Select(assembly => assembly.Key)
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>The obfuscated assemblies that are not built at all (a renamed or deleted asmdef), sorted.</summary>
        public static List<string> ObfuscatedAssembliesNotBuilt(IEnumerable<string> playerAssemblies,
            IEnumerable<string> obfuscatedAssemblies)
        {
            var built = new HashSet<string>(playerAssemblies) { ObfuzRuntimeAssembly };
            return obfuscatedAssemblies
                .Where(name => !built.Contains(name))
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        private static bool IsGameAssembly(string name, string asmdefPath)
        {
            if (name == DefaultAssembly)
                return true;
            if (string.IsNullOrEmpty(asmdefPath) || ThirdPartyInGameFolders.Contains(name))
                return false;

            string path = asmdefPath.Replace('\\', '/');
            return GameFolders.Any(folder => path.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
        }

        private static void CheckObfuscatedAssemblies(ObfuzSettings settings, List<string> errors)
        {
            List<KeyValuePair<string, string>> player = CompilationPipeline
                .GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies)
                .Select(assembly => new KeyValuePair<string, string>(assembly.name,
                    CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly.name)))
                .ToList();
            List<string> obfuscated = settings.assemblySettings.GetAssembliesToObfuscate();

            List<string> readable = GameAssembliesNotObfuscated(player, obfuscated);
            if (readable.Count > 0)
            {
                errors.Add("Our assemblies Obfuz would leave readable: " + string.Join(", ", readable) + ". Add each " +
                           "to Project Settings → Obfuz → Assembly Settings → Assemblies To Obfuscate and to " +
                           "Rules/obfuscation-passes.xml (or, for third-party code, to ObfuscationPreflight." +
                           nameof(ThirdPartyInGameFolders) + ").");
            }

            List<string> missing = ObfuscatedAssembliesNotBuilt(player.Select(assembly => assembly.Key), obfuscated);
            if (missing.Count > 0)
            {
                errors.Add("Assemblies To Obfuscate lists assemblies the build does not have (renamed or deleted?): " +
                           string.Join(", ", missing) + ".");
            }
        }

        /// <summary>
        /// The preloaded assets that use a script from an obfuscated assembly, each with those assemblies. Unity loads
        /// preloaded assets before <see cref="ObfuzBootstrap"/> sets the key, so their scripts' constructors would throw.
        /// </summary>
        public static List<string> PreloadedAssetsWithObfuscatedScripts(
            IEnumerable<KeyValuePair<string, IEnumerable<string>>> scriptAssembliesByAsset,
            IEnumerable<string> obfuscatedAssemblies)
        {
            var obfuscated = new HashSet<string>(obfuscatedAssemblies);
            return scriptAssembliesByAsset
                .Select(asset => (asset.Key, used: asset.Value.Where(obfuscated.Contains).Distinct().OrderBy(a => a, StringComparer.Ordinal).ToList()))
                .Where(asset => asset.used.Count > 0)
                .Select(asset => $"{asset.Key} ({string.Join(", ", asset.used)})")
                .ToList();
        }

        /// <summary>
        /// The obfuscated assemblies no pass rule file lists. Obfuz would run every enabled pass on them, the heavy ones
        /// included, so each must be decided on. Obfuz.Runtime is left out: Obfuz never transforms its method bodies.
        /// </summary>
        public static List<string> AssembliesWithoutPassRule(IEnumerable<string> obfuscatedAssemblies,
            IEnumerable<string> ruleFileTexts)
        {
            var listed = new HashSet<string>(ruleFileTexts
                .SelectMany(xml => XDocument.Parse(xml).Root?.Elements("assembly") ?? Enumerable.Empty<XElement>())
                .Select(assembly => (string)assembly.Attribute("name")));

            return obfuscatedAssemblies
                .Where(assembly => assembly != ObfuzRuntimeAssembly && !listed.Contains(assembly))
                .Distinct()
                .OrderBy(assembly => assembly, StringComparer.Ordinal)
                .ToList();
        }

        private static void CheckStaticKeyFile(SecretSettings secret, List<string> errors)
        {
            string path = secret.staticSecretKeyOutputPath ?? string.Empty;
            string expectedEnding = "/Resources/" + ObfuzBootstrap.StaticSecretKeyResource + ".bytes";

            if (!path.Replace('\\', '/').EndsWith(expectedEnding, StringComparison.Ordinal))
            {
                errors.Add($"Secret Settings → Static Secret Key Output Path must end with {expectedEnding}: " +
                           "that is where ObfuzBootstrap loads the key from.");
                return;
            }

            byte[] expected = KeyGenerator.GenerateKey(secret.defaultStaticSecretKey, VirtualMachine.SecretKeyLength);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(expected))
            {
                errors.Add($"{path} is missing or was made from another Default Static Secret Key: the game could not " +
                           "decrypt its constants. Run Obfuz → GenerateSecretKeyFile.");
            }
        }

        private static void CheckRenameProtection(SymbolObfuscationSettings symbols, List<string> errors)
        {
            if (!(symbols.ruleFiles ?? Array.Empty<string>()).Contains(ObfuscationPaths.UnityCallbackRulesFile))
            {
                errors.Add($"Symbol Obfus Settings → Rule Files must list {ObfuscationPaths.UnityCallbackRulesFile}, " +
                           "or buttons and animation events lose the methods they call.");
            }

            string policy = typeof(ProjectRenamePolicy).FullName;
            if (!(symbols.customRenamePolicyTypes ?? Array.Empty<string>()).Contains(policy))
            {
                errors.Add($"Symbol Obfus Settings → Custom Rename Policy Types must list {policy}, or enum names in " +
                           "analytics and the players' saves break.");
            }
        }

        private static void CheckPassRules(ObfuzSettings settings, List<string> errors)
        {
            string[] files = settings.obfuscationPassSettings.ruleFiles ?? Array.Empty<string>();
            string[] missing = files.Where(file => !File.Exists(file)).ToArray();
            if (missing.Length > 0)
            {
                errors.Add("Obfuscation Pass Settings → Rule Files lists files that do not exist: " + string.Join(", ", missing));
                return;
            }

            List<string> undecided = AssembliesWithoutPassRule(
                settings.assemblySettings.GetAssembliesToObfuscate(), files.Select(File.ReadAllText));
            if (undecided.Count > 0)
            {
                errors.Add($"Not in the pass rules ({string.Join(", ", files)}), so they would get every pass: " +
                           string.Join(", ", undecided) + ". Add each there as a light or a heavy assembly.");
            }
        }

        private static void CheckPreloadedAssets(ObfuzSettings settings, List<string> errors)
        {
            var scriptAssembliesByAsset = PlayerSettings.GetPreloadedAssets()
                .Where(asset => asset != null)
                .Select(AssetDatabase.GetAssetPath)
                .Where(path => !string.IsNullOrEmpty(path))
                .Select(path => new KeyValuePair<string, IEnumerable<string>>(path, AssetDatabase
                    .GetDependencies(path, true)
                    .Where(dependency => dependency.EndsWith(".cs", StringComparison.Ordinal))
                    .Select(CompilationPipeline.GetAssemblyNameFromScriptPath)
                    .Where(assembly => !string.IsNullOrEmpty(assembly))
                    .Select(assembly => Path.GetFileNameWithoutExtension(assembly))));

            List<string> offending = PreloadedAssetsWithObfuscatedScripts(
                scriptAssembliesByAsset, settings.assemblySettings.GetAssembliesToObfuscate());
            if (offending.Count > 0)
            {
                errors.Add("Player Settings → Preloaded Assets use obfuscated scripts: " + string.Join("; ", offending) +
                           ". Unity loads them before the decryption key is set, and their constructors would throw " +
                           "on the device. Remove them from Preloaded Assets (a Resources asset loads on demand anyway).");
            }
        }
    }
}
