using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;

namespace Game.Obfuscation.Tests
{
    internal sealed class UnityCallbackRulesTests
    {
        private static KeptMethod Method(string assembly, string type, string method, params string[] assets)
        {
            var kept = new KeptMethod { Assembly = assembly, TypeName = type, MethodName = method };
            foreach (string asset in assets)
                kept.AssetPaths.Add(asset);
            return kept;
        }

        [Test]
        public void Write_GroupsByAssemblyAndClass_InAStableOrder()
        {
            string xml = UnityCallbackRules.Write(new[]
            {
                Method("Game.UI", "Game.UI.Menu", "OnPlay", "Assets/Menu.prefab"),
                Method("Assembly-CSharp", "Slider", "UpdateProgress", "Assets/Loading.prefab"),
                Method("Assembly-CSharp", "Animator/Listener", "Invoke", "Assets/Run.fbx.meta"),
                Method("Game.UI", "Game.UI.Menu", "OnExit", "Assets/Menu.prefab"),
            });

            XElement root = XDocument.Parse(xml).Root;
            Assert.That(root.Name.LocalName, Is.EqualTo("obfuz"));
            Assert.That(root.Elements("assembly").Select(a => (string)a.Attribute("name")),
                Is.EqualTo(new[] { "Assembly-CSharp", "Game.UI" }));

            XElement menu = root.Elements("assembly").Last().Element("type");
            Assert.That((string)menu.Attribute("name"), Is.EqualTo("Game.UI.Menu"));
            Assert.That(menu.Elements("method").Select(m => (string)m.Attribute("name")), Is.EqualTo(new[] { "OnExit", "OnPlay" }));
            Assert.That(root.Descendants("method").All(m => (string)m.Attribute("obName") == "0"));
            Assert.That(root.Elements("assembly").First().Elements("type").Select(t => (string)t.Attribute("name")),
                Is.EqualTo(new[] { "Animator/Listener", "Slider" }));
        }

        [Test]
        public void Write_NamesTheAssetsThatCallEachMethod()
        {
            string xml = UnityCallbackRules.Write(new[]
            {
                Method("A", "T", "M", "Assets/1.prefab", "Assets/2.prefab", "Assets/3.prefab", "Assets/4.prefab", "Assets/5.prefab"),
            });

            string comment = XDocument.Parse(xml).Descendants().Nodes().OfType<XComment>().Single().Value;
            Assert.That(comment.Trim(), Is.EqualTo("1.prefab, 2.prefab, 3.prefab +2 more"));
        }

        [Test]
        public void Write_NothingToKeep_IsStillAValidRuleFile()
        {
            XElement root = XDocument.Parse(UnityCallbackRules.Write(Enumerable.Empty<KeptMethod>())).Root;

            Assert.That(root.Name.LocalName, Is.EqualTo("obfuz"));
            Assert.That(root.HasElements, Is.False);
        }

        [Test]
        public void Write_SameInputTwice_GivesTheSameText()
        {
            KeptMethod[] methods = { Method("A", "T", "M", "Assets/x.prefab") };

            Assert.That(UnityCallbackRules.Write(methods), Is.EqualTo(UnityCallbackRules.Write(methods)));
        }
    }
}
