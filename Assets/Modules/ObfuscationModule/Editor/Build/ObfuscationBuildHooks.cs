using System.Collections.Generic;
using System.IO;
using Obfuz.Settings;
using Obfuz.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Obfuscation
{
    /// <summary>
    /// What the module adds around Obfuz's own step, which rewrites the script DLLs right after they compile:
    /// <list type="bullet">
    /// <item>before the build — <see cref="ObfuscationPreflight"/>, the rules for methods assets call by name, and the
    /// naming mode (readable <c>$Name</c> in a development build, obfuscated names in a release one);</item>
    /// <item>after Obfuz — a failed obfuscation stops the build. Obfuz itself only logs it and lets the build ship the
    /// readable DLLs;</item>
    /// <item>after the build — a copy of the symbol mapping next to the built file, to decode its stack traces later.</item>
    /// </list>
    /// </summary>
    internal sealed class ObfuscationBuildHooks : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string LogTag = "[Obfuscation]";

        private static bool s_obfuscated;
        private static bool? s_debugNamesBefore;

        public int callbackOrder => 0;

        [InitializeOnLoadMethod]
        private static void ListenToObfuz()
        {
            ObfuscationProcess.OnObfuscationEnd -= OnObfuscationEnd;
            ObfuscationProcess.OnObfuscationEnd += OnObfuscationEnd;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            s_obfuscated = false;
            ObfuzSettings settings = ObfuzSettings.Instance;

            if (!settings.buildPipelineSettings.enable)
            {
                Debug.LogWarning($"{LogTag} Obfuz is off (Project Settings → Obfuz → Build Pipeline Settings → " +
                                 "Enable): this build ships readable code.");
                return;
            }

            List<string> errors = ObfuscationPreflight.Check(settings);
            if (errors.Count > 0)
                throw new BuildFailedException($"{LogTag} Not built:\n• " + string.Join("\n• ", errors));

            UnityCallbackRules.Regenerate(settings.assemblySettings.GetAssembliesToObfuscate());

            // Only for this build and only in memory: Obfuz reads the setting once, while it obfuscates.
            bool development = IsDevelopment(report);
            s_debugNamesBefore = settings.symbolObfusSettings.debug;
            settings.symbolObfusSettings.debug = development;
            Debug.Log(development
                ? $"{LogTag} Development build: symbols become $<original name>, readable in the Profiler and logs."
                : $"{LogTag} Release build: symbols get obfuscated names.");
        }

        private static void OnObfuscationEnd(ObfuscationEndEventArgs args)
        {
            RestoreNamingMode();

            if (!args.success)
            {
                throw new BuildFailedException($"{LogTag} Obfuz failed (see the errors above). The build would ship " +
                                               "readable code, so it is stopped.");
            }

            s_obfuscated = true;
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            RestoreNamingMode();

            // A development build writes its $Name mapping to Library and needs none to read its stack traces.
            if (!s_obfuscated || IsDevelopment(report))
                return;

            string mapping = ObfuzSettings.Instance.symbolObfusSettings.symbolMappingFile;
            string output = report.summary.outputPath;
            // An iOS build is a folder (the Xcode project) whose name has dots in the version: keep it whole.
            output = output.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string name = Directory.Exists(output)
                ? Path.GetFileName(output)
                : Path.GetFileNameWithoutExtension(output);
            string copy = Path.Combine(Path.GetDirectoryName(output) ?? ".", name + ObfuscationPaths.MappingCopySuffix);

            File.Copy(mapping, copy, true);
            Debug.Log($"{LogTag} Symbol mapping of this build: {copy}. Commit {mapping} too — it keeps the names " +
                      "the same in the next build.");
        }

        private static bool IsDevelopment(BuildReport report)
        {
            return (report.summary.options & BuildOptions.Development) != 0;
        }

        private static void RestoreNamingMode()
        {
            if (s_debugNamesBefore == null)
                return;

            ObfuzSettings.Instance.symbolObfusSettings.debug = s_debugNamesBefore.Value;
            s_debugNamesBefore = null;
        }
    }
}
