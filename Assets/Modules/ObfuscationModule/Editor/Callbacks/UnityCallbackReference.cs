namespace Game.Obfuscation
{
    /// <summary>A method Unity calls by its name: a UnityEvent listener, an animation event or a call like <c>Invoke("Name")</c>.</summary>
    internal readonly struct UnityCallbackReference
    {
        /// <summary>The class as Unity stores it for a UnityEvent listener (<c>Namespace.Type, Assembly</c>), or null.</summary>
        public readonly string TypeName;

        /// <summary>
        /// The GUID of the target's script, for a listener saved by an old Unity version without its class name, whose
        /// target is a component in the same file. Null otherwise.
        /// </summary>
        public readonly string ScriptGuid;

        public readonly string MethodName;

        /// <summary>The asset or script the reference was found in, relative to the project.</summary>
        public readonly string AssetPath;

        /// <summary>
        /// With neither <paramref name="typeName"/> nor <paramref name="scriptGuid"/> only the method name is known:
        /// animation events, calls in scripts, and old listeners whose target the file does not show.
        /// </summary>
        public UnityCallbackReference(string typeName, string methodName, string assetPath, string scriptGuid = null)
        {
            TypeName = string.IsNullOrEmpty(typeName) ? null : typeName;
            ScriptGuid = string.IsNullOrEmpty(scriptGuid) ? null : scriptGuid;
            MethodName = methodName;
            AssetPath = assetPath;
        }

        public bool IsNameOnly => TypeName == null && ScriptGuid == null;

        public override string ToString()
        {
            return (TypeName ?? ScriptGuid ?? "*") + "." + MethodName + " (" + AssetPath + ")";
        }
    }
}
