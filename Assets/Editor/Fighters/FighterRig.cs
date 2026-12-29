using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One of the three human models of the Beat'em-up template, opened for cutting: every vertex already stands in the rest pose
/// of the common skeleton (the one of PlayerRig), every triangle knows its UV island ("chart").
/// </summary>
public sealed class FighterRig
{
    public const string Models = "Assets/Art/Models/BeatEmUp/", Textures = "Assets/Art/Textures/BeatEmUp/";

    public readonly string Name;
    public readonly Geo Body = new Geo();
    public readonly Color32[] Colour, Normal, Occlusion;
    public readonly int Size;
    public int[] Chart;                        // per triangle
    public readonly List<ChartInfo> Charts = new List<ChartInfo>();

    public struct ChartInfo { public int Id, Tris; public Vector2 Min, Max; public Vector3 Centre; public float Area; public bool Flipped; public string Bone; }

    private static FighterRig _p1, _p2, _en;
    /// <summary>Bearded man: T-shirt, jeans, sneakers.</summary>
    public static FighterRig P1 => _p1 ??= new FighterRig("P1", Models + "Player/PlayerRig.FBX", "Player1_ColorMap", "Player1_NormalMap", "Player1_AO");
    /// <summary>Bald man: bare torso, cargo pants, knee pads, sneakers.</summary>
    public static FighterRig P2 => _p2 ??= new FighterRig("P2", Models + "Player/Player2Rig.FBX", "Player2_ColorMap", "Player2_NormalMap", "Player2_AO");
    /// <summary>Punk: vest over a tank top, slim trousers, buckled boots.</summary>
    public static FighterRig En => _en ??= new FighterRig("EN", Models + "Enemy/EnemyRig.FBX", "Enemy_D", "Enemy_N", "Enemy_AO");
    public static FighterRig Get(int i) => i == 0 ? P1 : i == 1 ? P2 : En;
    public static void Forget() { _p1 = _p2 = _en = null; FighterSkeleton.Forget(); }

    public int Index => Name == "P1" ? 0 : Name == "P2" ? 1 : 2;

    private FighterRig(string name, string model, string colour, string normal, string ao)
    {
        Name = name;
        Colour = Read(Textures + colour + ".png", out Size);
        Normal = Fit(Read(Textures + normal + ".png", out int s1), s1, Size); Occlusion = Fit(Read(Textures + ao + ".png", out int s2), s2, Size);

        var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(model));
        go.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
            UnityEngine.Mesh mesh = smr.sharedMesh;
            var skel = FighterSkeleton.Common;
            Transform[] bones = smr.bones; Matrix4x4[] bind = mesh.bindposes;
            var map = new int[bones.Length]; var mats = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Transform b = bones[i];
                while (b != null && skel.Index(b.name) < 0) b = b.parent;                  // e.g. the hair bones of the punk → head
                map[i] = b == null ? 0 : skel.Index(b.name);
                // rest pose of this model → its own bone → the same bone of the common skeleton
                Matrix4x4 rel = b == bones[i] || b == null ? bind[i] : b.worldToLocalMatrix * bones[i].localToWorldMatrix * bind[i];
                mats[i] = skel.World[map[i]] * rel;
            }
            Vector3[] p = mesh.vertices, n = mesh.normals; Vector2[] uv = mesh.uv; BoneWeight[] bw = mesh.boneWeights;
            for (int i = 0; i < p.Length; i++)
            {
                BoneWeight w = bw[i];
                Vector3 P = Vector3.zero, N = Vector3.zero;
                void Add(int b, float k) { if (k <= 0) return; P += mats[b].MultiplyPoint3x4(p[i]) * k; N += mats[b].MultiplyVector(n[i]) * k; }
                Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
                var v = new Geo.Vert { P = P, O = P, N = N.normalized, Uv = new Vector2(Mathf.Repeat(uv[i].x, 1f), Mathf.Repeat(uv[i].y, 1f)), Src = Index };
                v.W = new Geo.Weights(); v.W.Add(map[w.boneIndex0], w.weight0); v.W.Add(map[w.boneIndex1], w.weight1); v.W.Add(map[w.boneIndex2], w.weight2); v.W.Add(map[w.boneIndex3], w.weight3); v.W.Normalize();
                Body.V.Add(v);
            }
            for (int s = 0; s < mesh.subMeshCount; s++) foreach (int t in mesh.GetTriangles(s)) Body.T.Add(t);
            Body.Zone.AddRange(Enumerable.Repeat(0, Body.T.Count / 3));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        FindCharts();
    }

    private static Color32[] Read(string path, out int size)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(path));
        size = t.width;
        Color32[] c = t.GetPixels32();
        UnityEngine.Object.DestroyImmediate(t);
        return c;
    }

    private static Color32[] Fit(Color32[] c, int from, int to)
    {
        if (from == to) return c;
        var r = new Color32[to * to];
        for (int y = 0; y < to; y++) for (int x = 0; x < to; x++) r[y * to + x] = Sample(c, from, (x + 0.5f) / to, (y + 0.5f) / to);
        return r;
    }

    /// <summary>Bilinear sample of a square picture.</summary>
    public static Color Sample(Color32[] c, int size, float u, float v)
    {
        float x = u * size - 0.5f, y = v * size - 0.5f; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
        int X0 = Mathf.Clamp(x0, 0, size - 1), X1 = Mathf.Clamp(x0 + 1, 0, size - 1), Y0 = Mathf.Clamp(y0, 0, size - 1), Y1 = Mathf.Clamp(y0 + 1, 0, size - 1);
        return Color.Lerp(Color.Lerp(c[Y0 * size + X0], c[Y0 * size + X1], fx), Color.Lerp(c[Y1 * size + X0], c[Y1 * size + X1], fx), fy);
    }

    // Islands: triangles that share vertices and look the same way in UV space (mirrored halves become two islands).
    private void FindCharts()
    {
        int n = Body.T.Count / 3; var up = Enumerable.Range(0, n).ToArray();
        int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        var at = new Dictionary<(Vector3, Vector2, bool), int>();
        var flip = new bool[n];
        for (int t = 0; t < n; t++)
        {
            Vector2 a = Body.V[Body.T[t * 3]].Uv, b = Body.V[Body.T[t * 3 + 1]].Uv, c = Body.V[Body.T[t * 3 + 2]].Uv;
            flip[t] = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) > 0;
        }
        for (int t = 0; t < n; t++) for (int k = 0; k < 3; k++)
            {
                Geo.Vert v = Body.V[Body.T[t * 3 + k]];
                var key = (Round(v.P), new Vector2(Mathf.Round(v.Uv.x * 4096), Mathf.Round(v.Uv.y * 4096)), flip[t]);
                if (at.TryGetValue(key, out int o)) up[Root(o)] = Root(t); else at[key] = t;
            }
        var ids = new Dictionary<int, int>(); Chart = new int[n];
        foreach (var g in Enumerable.Range(0, n).GroupBy(Root).OrderByDescending(g => g.Count()))
        {
            int id = Charts.Count; Vector2 min = Vector2.one * 9, max = -Vector2.one * 9; Vector3 mid = Vector3.zero; float area = 0; var bones = new Dictionary<int, float>();
            foreach (int t in g)
            {
                Chart[t] = id;
                Vector2 a = Body.V[Body.T[t * 3]].Uv, b = Body.V[Body.T[t * 3 + 1]].Uv, c = Body.V[Body.T[t * 3 + 2]].Uv;
                area += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * 0.5f;
                for (int k = 0; k < 3; k++) { Geo.Vert v = Body.V[Body.T[t * 3 + k]]; min = Vector2.Min(min, v.Uv); max = Vector2.Max(max, v.Uv); mid += v.P; bones.TryGetValue(v.W.B0, out float w); bones[v.W.B0] = w + 1; }
            }
            Charts.Add(new ChartInfo { Id = id, Tris = g.Count(), Min = min, Max = max, Centre = mid / (g.Count() * 3), Area = area, Flipped = flip[g.First()], Bone = FighterSkeleton.Common.Names[bones.OrderByDescending(b => b.Value).First().Key] });
        }
    }

    private static Vector3 Round(Vector3 p) => new Vector3(Mathf.Round(p.x * 5000), Mathf.Round(p.y * 5000), Mathf.Round(p.z * 5000));

    /// <summary>The triangles that pass the test, as a new piece of geometry.</summary>
    public Geo Take(Func<int, bool> triangle, int zone = 0)
    {
        var g = Body.Take(triangle); for (int i = 0; i < g.Zone.Count; i++) g.Zone[i] = zone; return g;
    }
}

/// <summary>The common skeleton (PlayerRig): names, parents and rest pose.</summary>
public sealed class FighterSkeleton
{
    public readonly List<string> Names = new List<string>(); public readonly List<int> Parent = new List<int>();
    public readonly List<Matrix4x4> World = new List<Matrix4x4>();
    private readonly Dictionary<string, int> _index = new Dictionary<string, int>();
    private static FighterSkeleton _common;
    public static FighterSkeleton Common => _common ??= Load();
    public static void Forget() => _common = null;

    public int Index(string name) => _index.TryGetValue(name, out int i) ? i : -1;
    public Vector3 At(string name) => World[Index(name)].GetColumn(3);

    public int Add(string name, int parent, Matrix4x4 world)
    {
        _index[name] = Names.Count; Names.Add(name); Parent.Add(parent); World.Add(world); return Names.Count - 1;
    }

    public FighterSkeleton Copy()
    {
        var c = new FighterSkeleton();
        for (int i = 0; i < Names.Count; i++) c.Add(Names[i], Parent[i], World[i]);
        return c;
    }

    private static FighterSkeleton Load()
    {
        var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FighterRig.Models + "Player/PlayerRig.FBX"));
        go.hideFlags = HideFlags.HideAndDontSave; go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var s = new FighterSkeleton();
        void Walk(Transform t, int parent)
        {
            foreach (Transform c in t)
            {
                if (c.GetComponent<Renderer>() != null) continue;
                Walk(c, s.Add(c.name, parent, c.localToWorldMatrix));
            }
        }
        Walk(go.transform, -1);
        UnityEngine.Object.DestroyImmediate(go);
        return s;
    }
}
