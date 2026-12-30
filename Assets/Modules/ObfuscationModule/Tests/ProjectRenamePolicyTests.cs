using System;
using System.Collections.Generic;
using System.Linq;
using dnlib.DotNet;
using NUnit.Framework;
using Obfuz;

namespace Game.Obfuscation.Tests
{
    /// <summary>Runs the policy over this test assembly as Obfuz would: loaded by dnlib, as the assembly being obfuscated.</summary>
    internal sealed class ProjectRenamePolicyTests
    {
        private ModuleDefMD _module;
        private ObfuscationPassContext _previousContext;
        private ProjectRenamePolicy _policy;

        [OneTimeSetUp]
        public void LoadThisAssembly()
        {
            _module = ModuleDefMD.Load(typeof(ProjectRenamePolicyTests).Assembly.Location, ModuleDef.CreateModuleContext());
        }

        [OneTimeTearDown]
        public void Unload()
        {
            _module.Dispose();
        }

        [SetUp]
        public void CreatePolicy()
        {
            _previousContext = ObfuscationPassContext.Current;
            ObfuscationPassContext.Current = new ObfuscationPassContext { modulesToObfuscate = new List<ModuleDef> { _module } };
            _policy = new ProjectRenamePolicy(null);
        }

        [TearDown]
        public void RestoreContext()
        {
            ObfuscationPassContext.Current = _previousContext;
        }

        private TypeDef TypeOf(Type type)
        {
            return _module.Find(type.FullName, true);
        }

        private FieldDef Field(Type type, string name)
        {
            return TypeOf(type).Fields.Single(field => field.Name == name);
        }

        private PropertyDef Property(Type type, string name)
        {
            return TypeOf(type).Properties.Single(property => property.Name == name);
        }

        [Test]
        public void EnumMembers_KeepTheirNames_TheEnumItselfDoesNot()
        {
            Assert.That(_policy.NeedRename(Field(typeof(SampleEnum), nameof(SampleEnum.First))), Is.False);
            Assert.That(_policy.NeedRename(Field(typeof(SampleEnum), nameof(SampleEnum.Second))), Is.False);
            Assert.That(_policy.NeedRename(TypeOf(typeof(SampleEnum))), Is.True);
        }

        [Test]
        public void OdinSerializedMembers_KeepTheirNames()
        {
            Assert.That(_policy.NeedRename(Field(typeof(OdinHolder), "_odinField")), Is.False);
            Assert.That(_policy.NeedRename(Property(typeof(OdinHolder), nameof(OdinHolder.OdinProperty))), Is.False);
            Assert.That(_policy.NeedRename(Field(typeof(OdinHolder), "<OdinProperty>k__BackingField")), Is.False);
        }

        [Test]
        public void MembersOdinDoesNotSerialize_AreLeftToObfuz()
        {
            Assert.That(_policy.NeedRename(Field(typeof(OdinHolder), "_plainField")), Is.True);
            Assert.That(_policy.NeedRename(Property(typeof(OdinHolder), nameof(OdinHolder.PlainProperty))), Is.True);
            Assert.That(_policy.NeedRename(Field(typeof(OdinHolder), "<PlainProperty>k__BackingField")), Is.True);
        }

        [Test]
        public void SubclassOfSerializable_KeepsItsNameAndSerializedFields()
        {
            Assert.That(_policy.NeedRename(TypeOf(typeof(SubclassOfSerializable))), Is.False);
            Assert.That(_policy.NeedRename(TypeOf(typeof(GrandchildOfSerializable))), Is.False);
            Assert.That(_policy.NeedRename(Field(typeof(SubclassOfSerializable), nameof(SubclassOfSerializable.PublicValue))), Is.False);
            Assert.That(_policy.NeedRename(Field(typeof(SubclassOfSerializable), "_serialized")), Is.False);
        }

        [Test]
        public void SubclassOfSerializable_FieldsUnitySkips_AreLeftToObfuz()
        {
            Assert.That(_policy.NeedRename(Field(typeof(SubclassOfSerializable), "_notSerialized")), Is.True);
            Assert.That(_policy.NeedRename(Field(typeof(SubclassOfSerializable), nameof(SubclassOfSerializable.StaticValue))), Is.True);
        }

        [Test]
        public void SaveData_KeepsTheFieldsJsonUtilityWrites()
        {
            Assert.That(_policy.NeedRename(Field(typeof(SampleSaveData), nameof(SampleSaveData.Coins))), Is.False);
            Assert.That(_policy.NeedRename(Field(typeof(SampleSaveData), nameof(SampleSaveData.Entries))), Is.False);
            Assert.That(_policy.NeedRename(Field(typeof(SampleSaveData), "_serialized")), Is.False);
        }

        [Test]
        public void SaveData_ThroughABaseClass_KeepsItsOwnFieldsToo()
        {
            Assert.That(_policy.NeedRename(Field(typeof(DerivedSampleSaveData), nameof(DerivedSampleSaveData.Extra))), Is.False);
        }

        [Test]
        public void SaveData_FieldsJsonUtilitySkipsAndTheClassName_AreLeftToObfuz()
        {
            // The save is found by its key, not by its class: the class may be renamed.
            Assert.That(_policy.NeedRename(TypeOf(typeof(SampleSaveData))), Is.True);
            Assert.That(_policy.NeedRename(Field(typeof(SampleSaveData), "_notSerialized")), Is.True);
            Assert.That(_policy.NeedRename(Field(typeof(SampleSaveData), nameof(SampleSaveData.StaticValue))), Is.True);
        }

        [Test]
        public void SaveData_InterfaceName_MatchesTheSaveSystem()
        {
            Assert.That(typeof(Game.SaveSystem.ISavableData).FullName, Is.EqualTo(ProjectRenamePolicy.SavableDataInterface));
        }

        [Test]
        public void ClassesOutsideASerializableHierarchy_AreLeftToObfuz()
        {
            // The [Serializable] class itself is Obfuz's own business; it keeps it without this policy.
            Assert.That(_policy.NeedRename(TypeOf(typeof(SerializableBase))), Is.True);
            Assert.That(_policy.NeedRename(TypeOf(typeof(Unrelated))), Is.True);
            Assert.That(_policy.NeedRename(Field(typeof(Unrelated), "_serialized")), Is.True);
        }
    }
}
