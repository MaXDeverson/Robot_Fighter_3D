using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Game.Obfuscation
{
    /// <summary>A method Obfuz must not rename, with the assets that call it.</summary>
    internal sealed class KeptMethod
    {
        public string Assembly;

        /// <summary>The class as Obfuz matches it: <c>Namespace.Type</c>, nested classes joined with <c>/</c>.</summary>
        public string TypeName;

        public string MethodName;

        public SortedSet<string> AssetPaths = new SortedSet<string>(StringComparer.Ordinal);
    }

    internal sealed class UnityCallbackResolution
    {
        public readonly List<KeptMethod> KeptMethods = new List<KeptMethod>();

        /// <summary>Listeners whose class or method no longer exists — Unity cannot call them either.</summary>
        public readonly List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// Turns what <see cref="UnityCallbackScanner"/> found into the methods to keep, in the assemblies being obfuscated:
    /// a listener with a known class keeps the method on that class and on its base classes, where Unity also looks;
    /// a reference with only a name keeps every method of that name on our components.
    /// </summary>
    internal static class UnityCallbackResolver
    {
        private const BindingFlags DeclaredMethods = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public |
                                                     BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <param name="references">Found in the assets.</param>
        /// <param name="findType">Resolves Unity's <c>Namespace.Type, Assembly</c> name; null when the class is gone.</param>
        /// <param name="findScript">Resolves a script's GUID to its class; null when there is none.</param>
        /// <param name="componentTypes">Classes an animation event or an untyped listener can land on.</param>
        /// <param name="obfuscatedAssemblies">Names of the assemblies Obfuz renames.</param>
        public static UnityCallbackResolution Resolve(IEnumerable<UnityCallbackReference> references,
            Func<string, Type> findType, Func<string, Type> findScript, IEnumerable<Type> componentTypes,
            ICollection<string> obfuscatedAssemblies)
        {
            var resolution = new UnityCallbackResolution();
            var kept = new Dictionary<(string, string, string), KeptMethod>();
            Type[] obfuscatedComponents = componentTypes.Where(type => IsObfuscated(type, obfuscatedAssemblies)).ToArray();

            foreach (UnityCallbackReference reference in references)
            {
                if (reference.IsNameOnly)
                {
                    foreach (Type type in obfuscatedComponents)
                        KeepDeclared(type, reference, kept);
                    continue;
                }

                Type target;
                if (reference.TypeName != null)
                {
                    if (!obfuscatedAssemblies.Contains(AssemblyOf(reference.TypeName)))
                        continue;

                    target = findType(reference.TypeName);
                    if (target == null)
                    {
                        resolution.Warnings.Add($"{reference.AssetPath}: listener class '{reference.TypeName}' no " +
                                                $"longer exists (method '{reference.MethodName}').");
                        continue;
                    }
                }
                else
                {
                    // A deleted script or one outside the obfuscated assemblies: nothing of ours to keep.
                    target = findScript(reference.ScriptGuid);
                    if (target == null || !IsObfuscated(target, obfuscatedAssemblies))
                        continue;
                }

                bool found = false;
                for (Type type = target; type != null && IsObfuscated(type, obfuscatedAssemblies); type = type.BaseType)
                    found |= KeepDeclared(type, reference, kept);

                if (!found)
                {
                    resolution.Warnings.Add($"{reference.AssetPath}: '{target.FullName}' has no method " +
                                            $"'{reference.MethodName}' its listener calls.");
                }
            }

            resolution.KeptMethods.AddRange(kept.Values
                .OrderBy(method => method.Assembly, StringComparer.Ordinal)
                .ThenBy(method => method.TypeName, StringComparer.Ordinal)
                .ThenBy(method => method.MethodName, StringComparer.Ordinal));
            return resolution;
        }

        /// <summary>The name Obfuz (dnlib) gives a class: like <see cref="Type.FullName"/>, with <c>/</c> before nested classes.</summary>
        public static string ObfuzTypeName(Type type)
        {
            return type.FullName?.Replace('+', '/');
        }

        private static bool KeepDeclared(Type type, UnityCallbackReference reference,
            Dictionary<(string, string, string), KeptMethod> kept)
        {
            if (!type.GetMethods(DeclaredMethods).Any(method => method.Name == reference.MethodName))
                return false;

            string assembly = type.Assembly.GetName().Name;
            string typeName = ObfuzTypeName(type);
            var key = (assembly, typeName, reference.MethodName);

            if (!kept.TryGetValue(key, out KeptMethod method))
            {
                method = new KeptMethod { Assembly = assembly, TypeName = typeName, MethodName = reference.MethodName };
                kept.Add(key, method);
            }

            method.AssetPaths.Add(reference.AssetPath);
            return true;
        }

        private static bool IsObfuscated(Type type, ICollection<string> obfuscatedAssemblies)
        {
            return obfuscatedAssemblies.Contains(type.Assembly.GetName().Name);
        }

        /// <summary>Unity writes <c>Type, Assembly</c> without a version, so the assembly follows the last comma — also for generics.</summary>
        private static string AssemblyOf(string unityTypeName)
        {
            int comma = unityTypeName.LastIndexOf(',');
            return comma < 0 ? string.Empty : unityTypeName.Substring(comma + 1).Trim();
        }
    }
}
