using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.Obfuscation
{
    /// <summary>
    /// Writes <see cref="ObfuscationPaths.UnityCallbackRulesFile"/>: an Obfuz rule file that keeps the names of the
    /// methods assets and scripts call by name. Rewritten before every build, so a new button listener, animation event or
    /// <c>Invoke("Name")</c> is kept without anyone remembering to; the file is committed, so its diff shows what got added.
    /// </summary>
    internal static class UnityCallbackRules
    {
        private const string LogTag = "[Obfuscation]";
        private const int AssetsListedPerMethod = 3;

        /// <summary>The same as before a build, to see the file's diff without building.</summary>
        [MenuItem("Obfuz/Regenerate Unity Callback Rules", priority = 200)]
        private static void RegenerateFromMenu()
        {
            Regenerate(Obfuz.Settings.ObfuzSettings.Instance.assemblySettings.GetAssembliesToObfuscate());
            AssetDatabase.Refresh();
        }

        /// <summary>Scans the project and rewrites the file if its content changed. Returns what was kept.</summary>
        public static UnityCallbackResolution Regenerate(ICollection<string> obfuscatedAssemblies)
        {
            var warnings = new List<string>();
            List<UnityCallbackReference> references = UnityCallbackScanner.ScanProject(warnings: warnings);
            IEnumerable<Type> components = TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .Concat(TypeCache.GetTypesDerivedFrom<ScriptableObject>());

            UnityCallbackResolution resolution = UnityCallbackResolver.Resolve(
                references, typeName => Type.GetType(typeName, false), FindScriptClass, components, obfuscatedAssemblies);

            foreach (string warning in warnings.Concat(resolution.Warnings))
                Debug.LogWarning($"{LogTag} {warning}");

            string xml = Write(resolution.KeptMethods);
            string path = ObfuscationPaths.UnityCallbackRulesFile;
            if (!File.Exists(path) || File.ReadAllText(path) != xml)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, xml, new UTF8Encoding(false));
                Debug.Log($"{LogTag} Updated {path}: {resolution.KeptMethods.Count} method(s) called by name.");
            }

            return resolution;
        }

        /// <summary>The rule file for <paramref name="methods"/>, grouped by assembly and class in a stable order.</summary>
        public static string Write(IEnumerable<KeptMethod> methods)
        {
            var root = new XElement("obfuz");

            foreach (IGrouping<string, KeptMethod> assembly in methods
                         .OrderBy(method => method.Assembly, StringComparer.Ordinal)
                         .GroupBy(method => method.Assembly))
            {
                var assemblyElement = new XElement("assembly", new XAttribute("name", assembly.Key));

                foreach (IGrouping<string, KeptMethod> type in assembly
                             .OrderBy(method => method.TypeName, StringComparer.Ordinal)
                             .GroupBy(method => method.TypeName))
                {
                    var typeElement = new XElement("type", new XAttribute("name", type.Key));

                    foreach (KeptMethod method in type.OrderBy(method => method.MethodName, StringComparer.Ordinal))
                    {
                        typeElement.Add(new XComment(" " + DescribeAssets(method.AssetPaths) + " "));
                        typeElement.Add(new XElement("method",
                            new XAttribute("name", method.MethodName),
                            new XAttribute("obName", "0")));
                    }

                    assemblyElement.Add(typeElement);
                }

                root.Add(assemblyElement);
            }

            var document = new XDocument(
                new XComment(" Generated before every build by Game.Obfuscation (UnityCallbackRules), do not edit. " +
                             "Methods that scenes, prefabs, animations and scripts call by name, so Obfuz keeps their names. "),
                root);

            return document.ToString().Replace("\r\n", "\n") + "\n";
        }

        private static Type FindScriptClass(string guid)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass();
        }

        private static string DescribeAssets(IEnumerable<string> assetPaths)
        {
            List<string> names = assetPaths.Select(Path.GetFileName).Distinct().ToList();
            int more = names.Count - AssetsListedPerMethod;
            string listed = string.Join(", ", names.Take(AssetsListedPerMethod)) + (more > 0 ? $" +{more} more" : string.Empty);

            // "--" may not appear inside an XML comment.
            return listed.Replace("--", "- -");
        }
    }
}
