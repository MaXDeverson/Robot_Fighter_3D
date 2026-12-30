using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Obfuscation.Tests
{
    internal sealed class UnityCallbackScannerTests
    {
        private const string ButtonPrefab = @"%YAML 1.1
--- !u!114 &1
MonoBehaviour:
  m_OnClick:
    m_PersistentCalls:
      m_Calls:
      - m_Target: {fileID: 11}
        m_TargetAssemblyTypeName: Game.UI.MenuView, Assembly-CSharp
        m_MethodName: OnPlayClicked
        m_Mode: 1
      - m_Target: {fileID: 12}
        m_TargetAssemblyTypeName: UnityEngine.GameObject, UnityEngine
        m_MethodName: SetActive
        m_Mode: 6
      - m_Target: {fileID: 13}
        m_TargetAssemblyTypeName:
        m_MethodName: LegacyListener
        m_Mode: 1
      - m_Target: {fileID: 0}
        m_TargetAssemblyTypeName: Game.UI.MenuView, Assembly-CSharp
        m_MethodName:
        m_Mode: 1
";

        [Test]
        public void ParsePersistentCalls_ReadsEveryListenerWithAMethod()
        {
            var calls = UnityCallbackScanner.ParsePersistentCalls(ButtonPrefab, "Assets/Menu.prefab");

            Assert.That(calls.Select(call => call.TypeName + "|" + call.MethodName), Is.EqualTo(new[]
            {
                "Game.UI.MenuView, Assembly-CSharp|OnPlayClicked",
                "UnityEngine.GameObject, UnityEngine|SetActive",
                "|LegacyListener",
            }));
            Assert.That(calls.All(call => call.AssetPath == "Assets/Menu.prefab"));
        }

        [Test]
        public void ParsePersistentCalls_ListenerSavedWithoutAClass_KnowsOnlyTheMethod()
        {
            var calls = UnityCallbackScanner.ParsePersistentCalls(ButtonPrefab, "Assets/Menu.prefab");

            Assert.That(calls.Single(call => call.MethodName == "LegacyListener").IsNameOnly, Is.True);
        }

        [Test]
        public void ParsePersistentCalls_OldListener_IsTracedToItsTargetInTheSameFile()
        {
            const string yaml = @"%YAML 1.1
--- !u!1 &100
GameObject:
  m_Name: Panel
--- !u!114 &200
MonoBehaviour:
  m_GameObject: {fileID: 100}
  m_Script: {fileID: 11500000, guid: 0123456789abcdef0123456789abcdef, type: 3}
--- !u!114 &300
MonoBehaviour:
  m_OnClick:
    m_PersistentCalls:
      m_Calls:
      - m_Target: {fileID: 100}
        m_MethodName: SetActive
      - m_Target: {fileID: 200}
        m_MethodName: OnLegacyClick
      - m_Target: {fileID: 0}
        m_MethodName: Nothing
      - m_Target: {fileID: 11400000, guid: fedcba9876543210fedcba9876543210, type: 2}
        m_MethodName: OnAssetCall
";
            var calls = UnityCallbackScanner.ParsePersistentCalls(yaml, "Old.prefab");

            // SetActive lands on a GameObject and "Nothing" on no object: neither is our code.
            Assert.That(calls.Select(call => call.MethodName), Is.EqualTo(new[] { "OnLegacyClick", "OnAssetCall" }));
            Assert.That(calls[0].ScriptGuid, Is.EqualTo("0123456789abcdef0123456789abcdef"));
            Assert.That(calls[1].IsNameOnly, Is.True, "a target in another asset leaves only the name");
        }

        [Test]
        public void ParsePersistentCalls_ClassOfTheLastListenerDoesNotLeakIntoTheNextOne()
        {
            const string yaml = @"      - m_Target: {fileID: 1}
        m_TargetAssemblyTypeName: First, Assembly-CSharp
        m_MethodName: A
      - m_Target: {fileID: 2}
        m_MethodName: B
";
            var calls = UnityCallbackScanner.ParsePersistentCalls(yaml, "x.unity");

            Assert.That(calls[1].TypeName, Is.Null);
        }

        [Test]
        public void ParsePersistentCalls_QuotedClassName_IsUnquoted()
        {
            const string yaml = @"      - m_Target: {fileID: 1}
        m_TargetAssemblyTypeName: 'Game.Generic`1[[System.Int32, mscorlib]], Assembly-CSharp'
        m_MethodName: Run
";
            var calls = UnityCallbackScanner.ParsePersistentCalls(yaml, "x.prefab");

            Assert.That(calls.Single().TypeName, Is.EqualTo("Game.Generic`1[[System.Int32, mscorlib]], Assembly-CSharp"));
        }

        [Test]
        public void ParseAnimationEvents_ReadsClipAndModelImportEvents()
        {
            const string clip = @"  m_Events:
  - time: 0.5
    functionName: AnimationInvoke
    data: jump
  - time: 0.9
    functionName:
    data:
";
            const string modelMeta = @"    clipAnimations:
    - name: Running
      events:
      - time: 0.1
        functionName: Footstep
        data: left
";
            Assert.That(UnityCallbackScanner.ParseAnimationEvents(clip, "a.anim").Select(e => e.MethodName),
                Is.EqualTo(new[] { "AnimationInvoke" }));
            Assert.That(UnityCallbackScanner.ParseAnimationEvents(modelMeta, "Run.fbx.meta").Select(e => e.MethodName),
                Is.EqualTo(new[] { "Footstep" }));
            Assert.That(UnityCallbackScanner.ParseAnimationEvents(clip, "a.anim").All(e => e.TypeName == null));
        }
    
        [Test]
        public void ParseCallsByName_ReadsTheNamesWrittenInTheCode()
        {
            const string code = @"
                Invoke(""Ready"", 1f);
                Invoke (nameof(Hide), 2f);
                InvokeRepeating(nameof(Enemy.Attack), 0f, 1f);
                CancelInvoke(""Ready"");
                target.SendMessage (""Death"", SendMessageOptions.DontRequireReceiver);
                StartCoroutine(""KnockDown"", inflictor);
                StartCoroutine(Fade(""Panel""));
                Changed?.Invoke(value);
                CancelInvoke();";

            var calls = UnityCallbackScanner.ParseCallsByName(code, "Assets/_Scripts/Enemy.cs");

            Assert.That(calls.Select(call => call.MethodName),
                Is.EqualTo(new[] { "Ready", "Hide", "Attack", "Ready", "Death", "KnockDown" }));
            Assert.That(calls.All(call => call.IsNameOnly && call.AssetPath == "Assets/_Scripts/Enemy.cs"));
        }

        [Test]
        public void ParseCallsByName_WarnsWhereTheNameIsNotInTheCode()
        {
            const string code = @"
                target.SendMessage(_message);
                Invoke(_method, 1f);
                Invoke(onClosed);
                Changed.Invoke(cash, level);
                Invoke(nameof(Hide), 2f);
                target.SendMessage(""Death"");";
            var warnings = new List<string>();

            UnityCallbackScanner.ParseCallsByName(code, "Assets/_Scripts/Enemy.cs", warnings);

            Assert.That(warnings.Count, Is.EqualTo(2));
            Assert.That(warnings[0], Does.Contain("SendMessage(_message)"));
            Assert.That(warnings[1], Does.Contain("Invoke(_method, 1f)"));
        }
    }
}
