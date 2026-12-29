using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Small procedural extras worn by the robots: mohawks and shoulder spikes. They hang on the bones of the prefabs.</summary>
public static partial class NeonCharacterSetup
{
    private const string MeshDir = "Assets/Art/Models/Neon/";
    private const string GearMat = "Assets/Art/Materials/Neon/";
    private const string Players = "Assets/_Prefabs/Players/", Enemies = "Assets/_Prefabs/Enemies/";
    private const string Prefix = "Neon ";

    private static void AddAccessories()
    {
        Directory.CreateDirectory(MeshDir);
        Mesh mohawk = Save(Mohawk(7, 0.26f), "Mohawk"), crest = Save(Mohawk(5, 0.16f), "Crest"), spikes = Save(Spikes(), "Spikes");
        Material violet = Gear("Gear Violet", "FF4FD0", "8A35F5", "35E6FF", 0.55f), sun = Gear("Gear Sun", "FF7A14", "FFC23C", "FFF08A", 0.45f);
        Material steel = Gear("Gear Steel", "2A2834", "8E8AA6", "F4F0FF", 0f), pink = Gear("Gear Pink", "8E1460", "E8308F", "FF8AD0", 0.3f), hot = Gear("Gear Hot", "3A2430", "FF7A14", "FFD060", 0.35f);

        Dress(Players + "newaz_sharif (1).prefab", new Item("Head", "Mohawk", mohawk, violet, new Vector3(-0.155f, 0, 0)), Pad("Left", spikes, steel), Pad("Right", spikes, steel));
        Dress(Players + "newaz_bhai.prefab", new Item("Head", "Crest", crest, sun, new Vector3(-0.155f, 0, 0)));
        Dress(Players + "NAWAZ_GANJA.prefab", Pad("Left", spikes, steel), Pad("Right", spikes, steel));
        Dress(Enemies + "Wrestler.prefab", Pad("Left", spikes, hot), Pad("Right", spikes, hot));
        Dress(Enemies + "vimpire.prefab", new Item("Head", "Crest", crest, pink, new Vector3(-0.155f, 0, 0)));
    }

    /// <summary>Hangs the extras of the fighter's prefab on the same bones of its copy in the menu scene.</summary>
    public static void CopyGear(GameObject fighter)
    {
        foreach (Transform old in fighter.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith(Prefix)).ToArray())
            Object.DestroyImmediate(old.gameObject);
        SkinnedMeshRenderer body = fighter.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.gameObject.activeSelf && s.name.ToLower().StartsWith("body"));
        if (body == null) return;
        // matched by the paint: two fighters of the menu bear each other's names
        GameObject prefab = AssetDatabase.FindAssets("t:Prefab", new[] { Players.TrimEnd('/') }).Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(p => p.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.gameObject.activeSelf && s.name.ToLower().StartsWith("body") && s.sharedMaterial == body.sharedMaterial));
        if (prefab == null) return;
        foreach (Transform gear in prefab.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(Prefix)))
        {
            Transform bone = body.bones.FirstOrDefault(b => b != null && b.name == gear.parent.name);
            if (bone == null) { Debug.LogWarning(fighter.name + ": no bone " + gear.parent.name); continue; }
            Transform copy = Object.Instantiate(gear.gameObject, bone, false).transform;
            copy.name = gear.name;
            copy.gameObject.layer = body.gameObject.layer;
        }
    }

    private static Item Pad(string side, Mesh mesh, Material mat) => new Item("ShoulderPadBody_" + side, "Spikes", mesh, mat, Vector3.zero);

    private struct Item
    {
        public string Bone, Name; public Mesh Mesh; public Material Mat; public Vector3 Offset;
        public Item(string bone, string name, Mesh mesh, Material mat, Vector3 offset) { Bone = bone; Name = name; Mesh = mesh; Mat = mat; Offset = offset; }
    }

    private static void Dress(string prefab, params Item[] items)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            foreach (Transform old in root.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith(Prefix)).ToArray())
                Object.DestroyImmediate(old.gameObject);
            // the bones of the robot that is really shown (some prefabs also hold a hidden human skeleton)
            SkinnedMeshRenderer body = root.GetComponentsInChildren<SkinnedMeshRenderer>(false).First(s => s.name.ToLower().StartsWith("body"));
            foreach (Item item in items)
            {
                Transform bone = body.bones.FirstOrDefault(b => b != null && b.name == item.Bone);
                if (bone == null) { Debug.LogWarning(prefab + ": no bone " + item.Bone); continue; }
                var go = new GameObject(Prefix + item.Name, typeof(MeshFilter), typeof(MeshRenderer));
                go.layer = body.gameObject.layer;
                go.transform.SetParent(bone, false);
                go.transform.localScale = Vector3.one * 100f; // bones are in centimetres
                if (item.Name == "Spikes")
                {
                    // stand on top of the pad, whatever way its bone is turned in the prefab pose
                    go.transform.position = PadTop(root, bone, body);
                    go.transform.rotation = root.transform.rotation;
                }
                else
                {
                    go.transform.localPosition = item.Offset * 100f;
                    go.transform.localRotation = Facing(body, bone);
                }
                go.GetComponent<MeshFilter>().sharedMesh = item.Mesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = item.Mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Rotation that makes an item look forward and up like the head does, read from the bind pose.</summary>
    private static Quaternion Facing(SkinnedMeshRenderer body, Transform bone)
    {
        Matrix4x4[] bind = body.sharedMesh.bindposes;
        Matrix4x4 fromHead = bind[System.Array.IndexOf(body.bones, bone)] * bind[System.Array.IndexOf(body.bones, Head(body))].inverse;
        // the head bone of this skeleton: -Y is the face, -X the top of the skull
        return Quaternion.LookRotation(fromHead.MultiplyVector(Vector3.down), fromHead.MultiplyVector(Vector3.left));
    }

    private static Transform Head(SkinnedMeshRenderer body) => body.bones.First(b => b != null && b.name == "Head");

    /// <summary>Highest point of the shoulder armour that moves with this bone.</summary>
    private static Vector3 PadTop(GameObject root, Transform bone, SkinnedMeshRenderer body)
    {
        SkinnedMeshRenderer arm = root.GetComponentsInChildren<SkinnedMeshRenderer>(false).First(s => s.name.StartsWith("Arm"));
        int index = System.Array.IndexOf(arm.bones, bone);
        var baked = new Mesh();
        arm.BakeMesh(baked, true);
        Vector3[] v = baked.vertices;
        BoneWeight[] w = arm.sharedMesh.boneWeights;
        Vector3 sum = Vector3.zero; int n = 0; float top = float.MinValue;
        for (int i = 0; i < v.Length; i++)
        {
            if (w[i].boneIndex0 != index) continue;
            Vector3 p = arm.transform.TransformPoint(v[i]);
            top = Mathf.Max(top, p.y); sum += p; n++;
        }
        Object.DestroyImmediate(baked);
        if (n == 0) return bone.position;
        Vector3 c = sum / n;
        return new Vector3(c.x, top - 0.015f, c.z);
    }

    // ---------------------------------------------------------------- shapes (metres, y up, z forward, uv.y = height)

    private class Shape
    {
        public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>();
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ua, float ub, float uc, float ud)
        {
            int i = V.Count;
            V.AddRange(new[] { a, b, c, d });
            U.AddRange(new[] { new Vector2(0.5f, ua), new Vector2(0.5f, ub), new Vector2(0.5f, uc), new Vector2(0.5f, ud) });
            T.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        /// <summary>Box between a lower and an upper rectangle (centre, half width x, half length z).</summary>
        public void Block(Vector3 lo, Vector2 loHalf, Vector3 hi, Vector2 hiHalf, float u0, float u1)
        {
            Vector3 L(int k) => lo + new Vector3((k == 0 || k == 3 ? -1 : 1) * loHalf.x, 0, (k < 2 ? 1 : -1) * loHalf.y);
            Vector3 H(int k) => hi + new Vector3((k == 0 || k == 3 ? -1 : 1) * hiHalf.x, 0, (k < 2 ? 1 : -1) * hiHalf.y);
            for (int k = 0; k < 4; k++) { int m = (k + 1) % 4; Quad(L(k), H(k), H(m), L(m), u0, u1, u1, u0); }
            Quad(H(0), H(3), H(2), H(1), u1, u1, u1, u1);
        }
        public Mesh Bake()
        {
            var mesh = new Mesh();
            mesh.SetVertices(V); mesh.SetUVs(0, U); mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }

    private static Mesh Mohawk(int blades, float height)
    {
        var s = new Shape();
        for (int k = 0; k < blades; k++)
        {
            float t = k / (blades - 1f), a = Mathf.Lerp(-38f, 78f, t) * Mathf.Deg2Rad; // around the skull, from the forehead to the neck
            var dir = new Vector3(0, Mathf.Cos(a), -Mathf.Sin(a));
            float h = height * (0.62f + 0.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.9f + 0.12f))) * (k % 2 == 0 ? 1f : 0.82f);
            Vector3 lo = new Vector3(0, -0.13f, 0) + dir * 0.13f, hi = lo + dir * h + new Vector3(0, 0, -0.45f * h);
            s.Block(lo, new Vector2(0.030f, 0.042f), Vector3.Lerp(lo, hi, 0.55f), new Vector2(0.026f, 0.036f), 0f, 0.55f);
            s.Block(Vector3.Lerp(lo, hi, 0.55f), new Vector2(0.026f, 0.036f), hi, new Vector2(0.008f, 0.010f), 0.55f, 1f);
        }
        return s.Bake();
    }

    private static Mesh Spikes()
    {
        var s = new Shape();
        for (int k = -1; k <= 1; k++)
        {
            var lo = new Vector3(k * 0.012f, -0.01f, k * 0.115f);
            s.Block(lo, new Vector2(0.040f, 0.040f), lo + Vector3.up * 0.03f, new Vector2(0.034f, 0.034f), 0f, 0.2f);
            s.Block(lo + Vector3.up * 0.03f, new Vector2(0.028f, 0.028f), lo + Vector3.up * (k == 0 ? 0.17f : 0.13f), new Vector2(0.002f, 0.002f), 0.3f, 1f);
        }
        return s.Bake();
    }

    private static Mesh Save(Mesh mesh, string name)
    {
        string path = MeshDir + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        old.Clear();
        EditorUtility.CopySerialized(mesh, old);
        old.name = name;
        Object.DestroyImmediate(mesh);
        return old;
    }

    private static Material Gear(string name, string low, string mid, string high, float glow)
    {
        string texPath = "Assets/Art/Textures/Neon/" + name + ".png";
        var t = new Texture2D(4, 64, TextureFormat.RGB24, false);
        for (int y = 0; y < 64; y++)
        {
            float k = y / 63f;
            Color c = k < 0.5f ? Color.Lerp(Hex(low), Hex(mid), k * 2) : Color.Lerp(Hex(mid), Hex(high), k * 2 - 1);
            for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
        }
        File.WriteAllBytes(texPath, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(texPath);
        NeonStageBuilder.Import(texPath, false, true, TextureWrapMode.Clamp, false, 64, 1);
        string path = GearMat + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Neon/Character")); AssetDatabase.CreateAsset(m, path); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        m.SetTexture("_BaseMap", tex);
        m.SetTexture("_EmissionMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetColor("_EmissionColor", Color.white * glow);
        Common(m);
        return m;
    }
}
