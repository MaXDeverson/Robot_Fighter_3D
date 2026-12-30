namespace Game.Obfuscation
{
    /// <summary>
    /// Files the module writes, relative to the project root as Obfuz takes them. Everything else Obfuz reads (rules,
    /// key, encryption VM, symbol mapping) is set in Project Settings → Obfuz and read from there.
    /// </summary>
    internal static class ObfuscationPaths
    {
        /// <summary>Rewritten before every build by <see cref="UnityCallbackRules"/>; listed in Symbol Obfus Settings → Rule Files.</summary>
        public const string UnityCallbackRulesFile = "Assets/Modules/ObfuscationModule/Rules/unity-callbacks.generated.xml";

        /// <summary>Appended to the build's file name for the copy of the symbol mapping put next to it.</summary>
        public const string MappingCopySuffix = ".symbol-mapping.xml";
    }
}
