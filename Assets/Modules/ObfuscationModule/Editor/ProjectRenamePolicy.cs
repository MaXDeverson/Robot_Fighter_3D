using System.Collections.Generic;
using dnlib.DotNet;
using Obfuz;
using Obfuz.ObfusPasses.SymbolObfus.Policies;

namespace Game.Obfuscation
{
    /// <summary>
    /// Keeps the names Obfuz's own Unity rules would rename although the game still finds them by name in a build:
    /// <list type="bullet">
    /// <item>enum members — their names reach analytics and logs through <c>ToString()</c> and come back through
    /// <c>Enum.Parse</c>;</item>
    /// <item>fields and properties marked <c>[OdinSerialize]</c> — Odin stores data under member names, so a renamed
    /// member reads back empty;</item>
    /// <item>subclasses of our own <c>[Serializable]</c> classes, with their serialized fields — Odin and
    /// <c>[SerializeReference]</c> store the concrete class name, and Obfuz keeps only classes that carry the attribute
    /// themselves, while C# does not inherit it;</item>
    /// <item>the fields of the save data — classes implementing <c>Game.SaveSystem.ISavableData</c>, directly or
    /// through a base class. <c>JsonUtility</c> writes every field under its name, and the top-level save classes are
    /// not <c>[Serializable]</c> (they need not be), so Obfuz would rename their fields: every save written before the
    /// build would read back empty. Their own names may go — the save is found by its key, not by its class.</item>
    /// </list>
    /// Registered under Project Settings → Obfuz → Symbol Obfus Settings → Custom Rename Policy Types. Obfuz renames a
    /// symbol only when every policy agrees, so <c>false</c> here keeps a name and <c>true</c> leaves it to the others.
    /// Public because Obfuz creates it by its type name.
    /// </summary>
    public sealed class ProjectRenamePolicy : ObfuscationPolicyBase
    {
        private const string OdinSerializeAttribute = "Sirenix.Serialization.OdinSerializeAttribute";
        private const string SerializeFieldAttribute = "UnityEngine.SerializeField";
        private const string BackingFieldSuffix = ">k__BackingField";

        /// <summary>By name: the save system is one of the obfuscated assemblies, not a reference of this editor code.</summary>
        internal const string SavableDataInterface = "Game.SaveSystem.ISavableData";

        private readonly HashSet<ModuleDef> _obfuscatedModules;
        private readonly Dictionary<TypeDef, bool> _hasSerializableBase = new Dictionary<TypeDef, bool>();
        private readonly Dictionary<TypeDef, bool> _isSaveData = new Dictionary<TypeDef, bool>();

        /// <summary>Obfuz creates custom policies through a one-argument constructor and passes <c>null</c>.</summary>
        public ProjectRenamePolicy(object unused)
        {
            _obfuscatedModules = new HashSet<ModuleDef>(ObfuscationPassContext.Current.modulesToObfuscate);
        }

        public override bool NeedRename(TypeDef typeDef)
        {
            return !HasSerializableBase(typeDef);
        }

        public override bool NeedRename(FieldDef fieldDef)
        {
            TypeDef type = fieldDef.DeclaringType;

            if (type.IsEnum || IsOdinSerialized(fieldDef.CustomAttributes) || IsOdinSerializedBackingField(fieldDef))
                return false;

            bool serializedByUnity = !fieldDef.IsStatic &&
                                     (fieldDef.IsPublic || fieldDef.CustomAttributes.Find(SerializeFieldAttribute) != null);
            return !(serializedByUnity && (HasSerializableBase(type) || IsSaveData(type)));
        }

        public override bool NeedRename(PropertyDef propertyDef)
        {
            return !IsOdinSerialized(propertyDef.CustomAttributes);
        }

        private static bool IsOdinSerialized(CustomAttributeCollection attributes)
        {
            return attributes.Find(OdinSerializeAttribute) != null;
        }

        /// <summary>The compiler-made field behind <c>[OdinSerialize] T Name { get; set; }</c>, named <c>&lt;Name&gt;k__BackingField</c>.</summary>
        private static bool IsOdinSerializedBackingField(FieldDef fieldDef)
        {
            string name = fieldDef.Name;
            if (!name.StartsWith("<") || !name.EndsWith(BackingFieldSuffix))
                return false;

            string propertyName = name.Substring(1, name.Length - 1 - BackingFieldSuffix.Length);
            foreach (PropertyDef property in fieldDef.DeclaringType.Properties)
            {
                if (property.Name == propertyName)
                    return IsOdinSerialized(property.CustomAttributes);
            }
            return false;
        }

        /// <summary>
        /// Whether a base class of ours (in an assembly being obfuscated) is <c>[Serializable]</c>. Base classes from
        /// other assemblies do not count: half of .NET is <c>[Serializable]</c> (exceptions, attributes, delegates).
        /// </summary>
        private bool HasSerializableBase(TypeDef typeDef)
        {
            if (_hasSerializableBase.TryGetValue(typeDef, out bool cached))
                return cached;

            bool result = false;
            for (TypeDef baseType = BaseTypeOf(typeDef);
                 baseType != null && _obfuscatedModules.Contains(baseType.Module);
                 baseType = BaseTypeOf(baseType))
            {
                if (baseType.IsSerializable)
                {
                    result = true;
                    break;
                }
            }

            _hasSerializableBase[typeDef] = result;
            return result;
        }

        /// <summary>
        /// Whether the class or one of its base classes implements <see cref="SavableDataInterface"/>: the class itself
        /// may hold no fields, or add its own to an inherited
        /// save. An unresolvable base ends the search, like in <see cref="HasSerializableBase"/>.
        /// </summary>
        private bool IsSaveData(TypeDef typeDef)
        {
            if (typeDef == null)
                return false;
            if (_isSaveData.TryGetValue(typeDef, out bool cached))
                return cached;

            bool result = false;
            foreach (InterfaceImpl implemented in typeDef.Interfaces)
            {
                if (implemented.Interface?.FullName == SavableDataInterface)
                {
                    result = true;
                    break;
                }
            }

            result = result || IsSaveData(BaseTypeOf(typeDef));
            _isSaveData[typeDef] = result;
            return result;
        }

        /// <summary>Like Obfuz's <c>MetaUtil.GetBaseTypeDef</c>, but gives null instead of throwing for an unresolvable base.</summary>
        private static TypeDef BaseTypeOf(TypeDef typeDef)
        {
            ITypeDefOrRef baseType = typeDef.BaseType;
            if (baseType == null)
                return null;

            TypeDef resolved = baseType.ResolveTypeDef();
            if (resolved != null)
                return resolved;

            GenericInstSig genericBase = (baseType as TypeSpec)?.TypeSig.ToGenericInstSig();
            return genericBase?.GenericType.TypeDefOrRef.ResolveTypeDef();
        }
    }
}
