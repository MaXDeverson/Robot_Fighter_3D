using System.Collections.Generic;
using NUnit.Framework;
using Obfuz.Settings;

namespace Game.Obfuscation.Tests
{
    internal sealed class ObfuscationPreflightTests
    {
        [Test]
        public void AssembliesWithoutPassRule_AreTheOnesNoFileLists()
        {
            const string light = "<obfuz><assembly name=\"Game.A\" enable=\"SymbolObfus\"/></obfuz>";
            const string heavy = "<obfuz><assembly name=\"Game.B\"><type name=\"X*\" enable=\"+CallObfus\"/></assembly></obfuz>";

            var undecided = ObfuscationPreflight.AssembliesWithoutPassRule(
                new[] { "Game.C", "Game.A", "Game.B", "Assembly-CSharp", "Game.C" }, new[] { light, heavy });

            Assert.That(undecided, Is.EqualTo(new[] { "Assembly-CSharp", "Game.C" }));
        }

        [Test]
        public void AssembliesWithoutPassRule_ObfuzRuntimeNeedsNoRule()
        {
            var undecided = ObfuscationPreflight.AssembliesWithoutPassRule(new[] { "Obfuz.Runtime" }, new[] { "<obfuz/>" });

            Assert.That(undecided, Is.Empty);
        }

        [Test]
        public void GameAssembliesNotObfuscated_AreOursThatObfuzDoesNotList()
        {
            var player = new Dictionary<string, string>
            {
                ["Assembly-CSharp"] = null,
                ["Game.Listed"] = "Assets/Modules/Listed/Game.Listed.asmdef",
                ["Game.NewModule"] = "Assets/Modules/New/Game.NewModule.asmdef",
                ["Game.Ads.AdmobImplementation"] = "Assets/_Scripts/Ads/AdmobImplementation/Game.Ads.AdmobImplementation.asmdef",
                ["Boxophobic.Utils.Scripts"] = "Assets/Art/Skyboxes/Boxophobic.Utils.Scripts.asmdef",
                ["Zenject"] = "Assets/Plugins/Zenject/zenject.asmdef",
                ["UniTask"] = "Packages/com.cysharp.unitask/UniTask.asmdef",
            };

            var readable = ObfuscationPreflight.GameAssembliesNotObfuscated(player, new[] { "Game.Listed" });

            Assert.That(readable, Is.EqualTo(new[] { "Assembly-CSharp", "Game.Ads.AdmobImplementation", "Game.NewModule" }));
        }

        [Test]
        public void ObfuscatedAssembliesNotBuilt_AreListedButMissing_ObfuzRuntimeIsAlwaysThere()
        {
            var missing = ObfuscationPreflight.ObfuscatedAssembliesNotBuilt(
                new[] { "Assembly-CSharp", "Game.A" }, new[] { "Game.A", "Game.Renamed", "Obfuz.Runtime", "Assembly-CSharp" });

            Assert.That(missing, Is.EqualTo(new[] { "Game.Renamed" }));
        }

        [Test]
        public void PreloadedAssetsWithObfuscatedScripts_NameTheAssetAndItsObfuscatedAssemblies()
        {
            var assets = new Dictionary<string, IEnumerable<string>>
            {
                ["Assets/Resources/ProjectContext.prefab"] = new[] { "Zenject", "Game.Ads", "Assembly-CSharp", "Game.Ads" },
                ["Assets/ProjectSettings/UIEffectProjectSettings.asset"] = new[] { "Coffee.UIEffect" },
            };

            var offending = ObfuscationPreflight.PreloadedAssetsWithObfuscatedScripts(
                assets, new[] { "Assembly-CSharp", "Game.Ads" });

            Assert.That(offending, Is.EqualTo(new[] { "Assets/Resources/ProjectContext.prefab (Assembly-CSharp, Game.Ads)" }));
        }

        /// <summary>
        /// The project's own setup: keys, key file, rename protection, pass rules for every assembly, no obfuscated
        /// script among the preloaded assets.
        /// </summary>
        [Test]
        public void TheProjectSetup_PassesThePreflight()
        {
            Assert.That(ObfuscationPreflight.Check(ObfuzSettings.Instance), Is.Empty);
        }
    }
}
