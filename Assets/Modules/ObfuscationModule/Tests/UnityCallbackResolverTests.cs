using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Game.Obfuscation.Tests
{
    internal sealed class UnityCallbackResolverTests
    {
        private static readonly string TestAssembly = typeof(CallbackReceiver).Assembly.GetName().Name;

        private static readonly Type[] Components =
        {
            typeof(CallbackReceiverBase), typeof(CallbackReceiver), typeof(OtherComponent), typeof(Outer.NestedReceiver),
            typeof(MonoBehaviour),
        };

        private static Type FindScript(string guid)
        {
            switch (guid)
            {
                case "receiver": return typeof(CallbackReceiver);
                case "engine": return typeof(MonoBehaviour);
                default: return null;
            }
        }

        private static UnityCallbackResolution Resolve(params UnityCallbackReference[] references)
        {
            return UnityCallbackResolver.Resolve(references, name => Type.GetType(name, false), FindScript, Components,
                new[] { TestAssembly });
        }

        private static UnityCallbackReference Listener(Type type, string method, string asset = "Assets/A.prefab")
        {
            return new UnityCallbackReference(type.FullName + ", " + TestAssembly, method, asset);
        }

        private static string[] Kept(UnityCallbackResolution resolution)
        {
            return resolution.KeptMethods.Select(method => method.TypeName + "." + method.MethodName).ToArray();
        }

        [Test]
        public void Listener_KeepsTheMethodOnTheClassThatDeclaresIt()
        {
            var resolution = Resolve(
                Listener(typeof(CallbackReceiver), "OnClicked"),
                Listener(typeof(CallbackReceiver), "OnBaseClicked"));

            Assert.That(Kept(resolution), Is.EquivalentTo(new[]
            {
                "Game.Obfuscation.Tests.CallbackReceiver.OnClicked",
                "Game.Obfuscation.Tests.CallbackReceiverBase.OnBaseClicked",
            }));
            Assert.That(resolution.KeptMethods.All(method => method.Assembly == TestAssembly));
            Assert.That(resolution.Warnings, Is.Empty);
        }

        [Test]
        public void NameOnly_KeepsTheMethodOnEveryComponentThatHasIt()
        {
            var resolution = Resolve(new UnityCallbackReference(null, "AnimationHit", "Assets/Jump.anim"));

            Assert.That(Kept(resolution), Is.EquivalentTo(new[]
            {
                "Game.Obfuscation.Tests.CallbackReceiver.AnimationHit",
                "Game.Obfuscation.Tests.OtherComponent.AnimationHit",
            }));
        }

        [Test]
        public void OldListenerTracedToAScript_KeepsTheMethodOnThatScriptOnly()
        {
            var resolution = Resolve(
                new UnityCallbackReference(null, "OnBaseClicked", "Old.prefab", "receiver"),
                new UnityCallbackReference(null, "AnimationHit", "Old.prefab", "engine"),
                new UnityCallbackReference(null, "AnimationHit", "Old.prefab", "deleted"));

            Assert.That(Kept(resolution), Is.EqualTo(new[] { "Game.Obfuscation.Tests.CallbackReceiverBase.OnBaseClicked" }));
            Assert.That(resolution.Warnings, Is.Empty);
        }

        [Test]
        public void NestedClass_IsNamedTheWayObfuzMatchesIt()
        {
            var resolution = Resolve(Listener(typeof(Outer.NestedReceiver), "OnNestedClicked"));

            Assert.That(Kept(resolution), Is.EqualTo(new[] { "Game.Obfuscation.Tests.Outer/NestedReceiver.OnNestedClicked" }));
        }

        [Test]
        public void ListenerOnAnAssemblyNotObfuscated_IsIgnored()
        {
            var resolution = Resolve(new UnityCallbackReference("UnityEngine.GameObject, UnityEngine", "SetActive", "a.unity"));

            Assert.That(resolution.KeptMethods, Is.Empty);
            Assert.That(resolution.Warnings, Is.Empty);
        }

        [Test]
        public void ListenerOfAMissingClassOrMethod_IsWarnedAbout()
        {
            var resolution = Resolve(
                new UnityCallbackReference("Game.Obfuscation.Tests.Deleted, " + TestAssembly, "Gone", "a.prefab"),
                Listener(typeof(CallbackReceiver), "Renamed"));

            Assert.That(resolution.KeptMethods, Is.Empty);
            Assert.That(resolution.Warnings.Count, Is.EqualTo(2));
        }

        [Test]
        public void SameMethodFromSeveralAssets_IsKeptOnceWithEveryAsset()
        {
            var resolution = Resolve(
                Listener(typeof(CallbackReceiver), "OnClicked", "Assets/B.prefab"),
                Listener(typeof(CallbackReceiver), "OnClicked", "Assets/A.prefab"));

            KeptMethod method = resolution.KeptMethods.Single();
            Assert.That(method.AssetPaths, Is.EqualTo(new[] { "Assets/A.prefab", "Assets/B.prefab" }));
        }
    }
}
