using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Studio
{
    /// <summary>The fighters of the game as actors of a picture.</summary>
    public static class Cast
    {
        private static int Muscle(string name) => Array.IndexOf(HumanTrait.MuscleName, name);

        /// <summary>A fighter in a pose: a moment of an animation ("Player/Char1@Kick1 0.4"), then single muscles ("Left Arm Down-Up" = -1..1).</summary>
        public static GameObject Pose(string fighter, string clip, params (string muscle, float value)[] fix)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FighterAssets.PrefabOf(fighter))); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var an = go.GetComponentInChildren<Animator>();
            if (clip != null) { string[] c = clip.Split(' '); var a = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Animations/BeatEmUp/" + c[0] + ".FBX").OfType<AnimationClip>().First(q => !q.name.StartsWith("__")); Fighter.PoseAt(go, a, float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture)); }
            if (fix.Length > 0) { using (var h = new HumanPoseHandler(an.avatar, an.transform)) { var p = new HumanPose(); h.GetHumanPose(ref p); foreach (var f in fix) { int i = Muscle(f.muscle); if (i < 0) throw new ArgumentException("no muscle " + f.muscle); p.muscles[i] = f.value; } h.SetHumanPose(ref p); } }
            return go;
        }

        /// <summary>Lets the ribbons of a posed fighter fly: every bone of a chain turns towards the wind, with waves.</summary>
        public static void Blow(GameObject go, Vector3 wind, float wave = 0.35f, float turns = 0.9f)
        {
            var cloth = go.GetComponentInChildren<ClothTails>(); if (cloth == null) return; var list = new SerializedObject(cloth).FindProperty("_tails"); wind.Normalize(); Vector3 side = Vector3.Cross(wind, Vector3.up).normalized, up = Vector3.Cross(side, wind).normalized;
            for (int i = 0; i < list.arraySize; i++)
            {
                int k = 0; for (var b = (Transform)list.GetArrayElementAtIndex(i).FindPropertyRelative("Root").objectReferenceValue; b != null; b = b.childCount > 0 ? b.GetChild(0) : null, k++)
                {
                    float a = k * turns + i * 1.9f; Vector3 way = (wind + up * (Mathf.Sin(a) * wave) + side * (Mathf.Cos(a * 0.8f) * wave * 0.6f)).normalized; b.rotation = Quaternion.FromToRotation(b.forward, Vector3.Slerp(b.forward, way, Mathf.Clamp01(0.55f + k * 0.3f))) * b.rotation;
                }
            }
        }

        /// <summary>Closed fists.</summary>
        public static IEnumerable<(string, float)> Fists(float close = -0.9f) { foreach (string s in new[] { "Left", "Right" }) { foreach (string f in new[] { "Index", "Middle", "Ring", "Little" }) for (int i = 1; i < 4; i++) yield return ($"{s} {f} {i} Stretched", close); yield return ($"{s} Thumb 2 Stretched", close * 0.4f); yield return ($"{s} Thumb 3 Stretched", close * 0.5f); } }

        // ------------------------------------------------------------------------------------------------ spectators

        private static List<(Mesh mesh, Matrix4x4 at, Material mat)> _crowd, _calm;
        private static List<(Mesh mesh, Matrix4x4 at, Material mat)> People(bool calm)
        {
            ref var all = ref calm ? ref _calm : ref _crowd; if (all != null && all[0].mesh != null) return all; all = new List<(Mesh, Matrix4x4, Material)>(); var dice = new System.Random(4); float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            foreach (string f in new[] { "Kao", "Jax", "Zero", "Alex", "Riot", "Krane", "Blaze", "Rick", "Vexa", "Jin" })
            {
                int kind = calm ? 3 : dice.Next(3); var fix = new List<(string, float)>(Fists()); void Up(string s) { fix.Add((s + " Arm Down-Up", R(0.85f, 1.25f))); fix.Add((s + " Arm Front-Back", R(-0.1f, 0.4f))); fix.Add((s + " Forearm Stretch", R(-0.35f, 0.75f))); } void Down(string s) { fix.Add((s + " Arm Down-Up", R(-0.5f, -0.1f))); fix.Add((s + " Arm Front-Back", R(0.3f, 0.7f))); fix.Add((s + " Forearm Stretch", R(-0.8f, -0.3f))); }
                foreach (string side in new[] { "Left", "Right" }) if (calm) { fix.Add((side + " Arm Down-Up", R(-0.75f, -0.6f))); fix.Add((side + " Arm Front-Back", R(0f, 0.2f))); fix.Add((side + " Forearm Stretch", R(0.6f, 0.9f))); } else if (kind != (side == "Left" ? 1 : 2)) Up(side); else Down(side); fix.Add(("Spine Left-Right", R(-0.3f, 0.3f))); fix.Add(("Head Turn Left-Right", R(-0.4f, 0.4f))); fix.Add(("Head Nod Down-Up", R(0f, 0.3f)));
                var go = Pose(f, null, fix.ToArray()); var s2 = go.GetComponentInChildren<SkinnedMeshRenderer>(); var m = new Mesh { name = "spectator", hideFlags = HideFlags.HideAndDontSave }; s2.BakeMesh(m, true); all.Add((m, go.transform.worldToLocalMatrix * s2.transform.localToWorldMatrix, s2.sharedMaterial)); Object.DestroyImmediate(go);
            }
            return all;
        }
        public static void Forget() { foreach (var l in new[] { _crowd, _calm }) if (l != null) foreach (var c in l) if (c.mesh != null) Object.DestroyImmediate(c.mesh); _crowd = _calm = null; }

        /// <summary>One spectator who looks at the fight.</summary>
        public static void Spectator(this Kit k, int who, float x, float y, float z, float turn, float size = 1, bool calm = false, float light = 0.30f) { var all = People(calm); var p = all[Mathf.Abs(who) % all.Count]; int s = k.Dim(p.mat, 256, light); k.Model(p.mesh, Matrix4x4.TRS(new Vector3(-x, y, z), Quaternion.Euler(0, turn, 0), Vector3.one * size) * p.at, i => s); }
    }
}
