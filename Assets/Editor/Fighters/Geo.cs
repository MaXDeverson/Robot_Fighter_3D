using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A piece of a fighter while it is being built: vertices with bone weights and the place their colour comes from, triangles
/// with a paint zone. Pieces are cut, bent, thickened and joined here and only then become a Unity mesh.
/// </summary>
public sealed class Geo
{
    /// <summary>Up to four bones of the common skeleton.</summary>
    public struct Weights
    {
        public int B0, B1, B2, B3; public float W0, W1, W2, W3;
        public static Weights One(int bone) => new Weights { B0 = bone, W0 = 1 };
        public void Add(int b, float w)
        {
            if (w <= 0) return;
            if (W0 > 0 && B0 == b) { W0 += w; return; }
            if (W1 > 0 && B1 == b) { W1 += w; return; }
            if (W2 > 0 && B2 == b) { W2 += w; return; }
            if (W3 > 0 && B3 == b) { W3 += w; return; }
            if (W0 <= 0) { B0 = b; W0 = w; } else if (W1 <= 0) { B1 = b; W1 = w; } else if (W2 <= 0) { B2 = b; W2 = w; } else if (W3 <= 0) { B3 = b; W3 = w; }
            else
            {   // full: the weakest one leaves
                float m = Mathf.Min(Mathf.Min(W0, W1), Mathf.Min(W2, W3)); if (w <= m) return;
                if (m == W0) { B0 = b; W0 = w; } else if (m == W1) { B1 = b; W1 = w; } else if (m == W2) { B2 = b; W2 = w; } else { B3 = b; W3 = w; }
            }
        }
        public void Normalize()
        {
            // strongest first, sum 1
            var l = new[] { (B0, W0), (B1, W1), (B2, W2), (B3, W3) }; Array.Sort(l, (x, y) => y.Item2.CompareTo(x.Item2));
            float s = l.Sum(x => x.Item2); if (s <= 0) { this = One(0); return; }
            (B0, W0) = (l[0].Item1, l[0].Item2 / s); (B1, W1) = (l[1].Item1, l[1].Item2 / s); (B2, W2) = (l[2].Item1, l[2].Item2 / s); (B3, W3) = (l[3].Item1, l[3].Item2 / s);
        }
        public static Weights Lerp(in Weights a, in Weights b, float t)
        {
            var r = new Weights(); float s = 1 - t;
            // through a small list so that nothing is lost before the strongest four are known
            var d = new Dictionary<int, float>(8);
            void Put(int i, float w) { if (w <= 0) return; d.TryGetValue(i, out float o); d[i] = o + w; }
            Put(a.B0, a.W0 * s); Put(a.B1, a.W1 * s); Put(a.B2, a.W2 * s); Put(a.B3, a.W3 * s); Put(b.B0, b.W0 * t); Put(b.B1, b.W1 * t); Put(b.B2, b.W2 * t); Put(b.B3, b.W3 * t);
            foreach (var kv in d.OrderByDescending(k => k.Value).Take(4)) r.Add(kv.Key, kv.Value);
            r.Normalize(); return r;
        }
        public float Of(int b) => (B0 == b ? W0 : 0) + (B1 == b ? W1 : 0) + (B2 == b ? W2 : 0) + (B3 == b ? W3 : 0);
    }

    public struct Vert
    {
        public Vector3 P, N;      // rest pose, metres
        public Vector2 Uv;        // source picture (Src >= 0) or own flat layout in metres (Src < 0)
        public int Src;           // 0 P1, 1 P2, 2 punk, -1 made here
        public Vector4 Q;         // free paint parameters of generated parts: along, across, random, extra
        public Vector3 O;         // where the point was on the common body before the figure was changed (for painting)
        public float Seam;        // 1 next to a joint of two pieces: the painted shading fades there
        public Weights W;
        public Vector2 At;        // place in the new atlas, filled by the packer
        public Vector4 Tan;
        public Color Tint;        // vertex colour: soft shade of parts that share a place in the picture

        public static Vert Lerp(in Vert a, in Vert b, float t) => new Vert
        {
            P = Vector3.LerpUnclamped(a.P, b.P, t), N = Vector3.LerpUnclamped(a.N, b.N, t).normalized, Uv = Vector2.LerpUnclamped(a.Uv, b.Uv, t), Src = a.Src,
            Q = Vector4.LerpUnclamped(a.Q, b.Q, t), O = Vector3.LerpUnclamped(a.O, b.O, t), Seam = Mathf.LerpUnclamped(a.Seam, b.Seam, t), W = Weights.Lerp(a.W, b.W, t), At = Vector2.LerpUnclamped(a.At, b.At, t), Tint = Color.LerpUnclamped(a.Tint, b.Tint, t),
        };
    }

    public readonly List<Vert> V = new List<Vert>(); public readonly List<int> T = new List<int>(); public readonly List<int> Zone = new List<int>();
    public int Tris => T.Count / 3;

    public Geo Copy() { var g = new Geo(); g.V.AddRange(V); g.T.AddRange(T); g.Zone.AddRange(Zone); return g; }

    public Geo Add(Geo o)
    {
        int k = V.Count; V.AddRange(o.V); foreach (int t in o.T) T.Add(t + k); Zone.AddRange(o.Zone); return this;
    }

    public Vector3 Mid(int tri) => (V[T[tri * 3]].P + V[T[tri * 3 + 1]].P + V[T[tri * 3 + 2]].P) / 3f;

    public Geo Take(Func<int, bool> keep)
    {
        var g = new Geo(); var map = new Dictionary<int, int>();
        for (int t = 0; t < Tris; t++)
        {
            if (!keep(t)) continue;
            for (int k = 0; k < 3; k++) { int i = T[t * 3 + k]; if (!map.TryGetValue(i, out int j)) { j = g.V.Count; map[i] = j; g.V.Add(V[i]); } g.T.Add(j); }
            g.Zone.Add(Zone[t]);
        }
        return g;
    }

    /// <summary>Keeps the side where the function is positive; triangles on the border are cut exactly along the line.</summary>
    public Geo Clip(Func<Vert, float> side)
    {
        var g = new Geo(); var map = new Dictionary<int, int>(); var cut = new Dictionary<(int, int), int>();
        var f = new float[V.Count]; for (int i = 0; i < f.Length; i++) { f[i] = side(V[i]); if (Mathf.Abs(f[i]) < 1e-6f) f[i] = 1e-6f; }
        int Old(int i) { if (!map.TryGetValue(i, out int j)) { j = g.V.Count; map[i] = j; g.V.Add(V[i]); } return j; }
        int New(int a, int b)
        {
            var key = a < b ? (a, b) : (b, a);
            if (!cut.TryGetValue(key, out int j)) { j = g.V.Count; cut[key] = j; g.V.Add(Vert.Lerp(V[key.Item1], V[key.Item2], f[key.Item1] / (f[key.Item1] - f[key.Item2]))); }
            return j;
        }
        void Tri(int a, int b, int c, int z) { g.T.Add(a); g.T.Add(b); g.T.Add(c); g.Zone.Add(z); }
        for (int t = 0; t < Tris; t++)
        {
            int a = T[t * 3], b = T[t * 3 + 1], c = T[t * 3 + 2], z = Zone[t];
            int inside = (f[a] > 0 ? 1 : 0) + (f[b] > 0 ? 1 : 0) + (f[c] > 0 ? 1 : 0);
            if (inside == 0) continue;
            if (inside == 3) { Tri(Old(a), Old(b), Old(c), z); continue; }
            if (inside == 1)
            {
                while (f[a] <= 0) (a, b, c) = (b, c, a);
                Tri(Old(a), New(a, b), New(c, a), z);
            }
            else
            {
                while (f[a] > 0) (a, b, c) = (b, c, a);           // a is the one outside
                int ab = New(a, b), ca = New(c, a); int B = Old(b), C = Old(c);
                Tri(ab, B, C, z); Tri(ab, C, ca, z);
            }
        }
        return g;
    }

    public Geo SetZone(int zone) { for (int i = 0; i < Zone.Count; i++) Zone[i] = zone; return this; }

    /// <summary>Moves vertices and turns their normals together with the surface.</summary>
    public Geo Bend(Func<Vert, Vector3> to)
    {
        Vector3[] was = SmoothNormals();
        for (int i = 0; i < V.Count; i++) { Vert v = V[i]; v.P = to(v); V[i] = v; }
        TurnNormals(was); return this;
    }

    public void TurnNormals(Vector3[] was)
    {
        Vector3[] now = SmoothNormals();
        for (int i = 0; i < V.Count; i++)
        {
            Vert v = V[i];
            if (was[i].sqrMagnitude > 0.1f && now[i].sqrMagnitude > 0.1f) v.N = (Quaternion.FromToRotation(was[i], now[i]) * v.N).normalized;
            V[i] = v;
        }
    }

    public static (int, int, int) Key(Vector3 p, float grid = 0.0004f) => (Mathf.RoundToInt(p.x / grid), Mathf.RoundToInt(p.y / grid), Mathf.RoundToInt(p.z / grid));

    /// <summary>Area-weighted normals that ignore UV seams.</summary>
    public Vector3[] SmoothNormals()
    {
        var sum = new Dictionary<(int, int, int), Vector3>();
        for (int t = 0; t < Tris; t++)
        {
            Vector3 a = V[T[t * 3]].P, b = V[T[t * 3 + 1]].P, c = V[T[t * 3 + 2]].P, n = Vector3.Cross(b - a, c - a);
            for (int k = 0; k < 3; k++) { var key = Key(V[T[t * 3 + k]].P); sum.TryGetValue(key, out Vector3 o); sum[key] = o + n; }
        }
        var r = new Vector3[V.Count];
        for (int i = 0; i < r.Length; i++) r[i] = sum.TryGetValue(Key(V[i].P), out Vector3 n) ? n.normalized : Vector3.zero;
        return r;
    }

    public Geo RecalcNormals() { Vector3[] n = SmoothNormals(); for (int i = 0; i < V.Count; i++) { Vert v = V[i]; if (n[i] != Vector3.zero) v.N = n[i]; V[i] = v; } return this; }

    /// <summary>Open edges (a → b in triangle order), found by position so that UV seams do not count.</summary>
    public List<(int a, int b)> Rims()
    {
        var count = new Dictionary<((int, int, int), (int, int, int)), int>();
        for (int t = 0; t < Tris; t++) for (int k = 0; k < 3; k++)
            {
                var a = Key(V[T[t * 3 + k]].P); var b = Key(V[T[t * 3 + (k + 1) % 3]].P); if (a.Equals(b)) continue;
                var key = Less(a, b) ? (a, b) : (b, a); count.TryGetValue(key, out int c); count[key] = c + 1;
            }
        var r = new List<(int, int)>();
        for (int t = 0; t < Tris; t++) for (int k = 0; k < 3; k++)
            {
                int i = T[t * 3 + k], j = T[t * 3 + (k + 1) % 3]; var a = Key(V[i].P); var b = Key(V[j].P); if (a.Equals(b)) continue;
                if (count[Less(a, b) ? (a, b) : (b, a)] == 1) r.Add((i, j));
            }
        return r;
    }
    private static bool Less((int, int, int) a, (int, int, int) b) => a.CompareTo(b) < 0;

    public Bounds Box() { var b = new Bounds(V[0].P, Vector3.zero); foreach (Vert v in V) b.Encapsulate(v.P); return b; }

    /// <summary>A static mesh in the rest pose for pictures; colours by zone or by the given function.</summary>
    public UnityEngine.Mesh ToStatic(Func<int, Color32> colour = null)
    {
        var m = new UnityEngine.Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        if (colour == null) { m.SetVertices(V.Select(v => v.P).ToList()); m.SetNormals(V.Select(v => v.N).ToList()); m.SetUVs(0, V.Select(v => v.Uv).ToList()); m.SetTriangles(T, 0); m.RecalculateTangents(); return m; }
        var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var q = new List<int>();
        for (int t = 0; t < Tris; t++) for (int k = 0; k < 3; k++) { Vert v = V[T[t * 3 + k]]; q.Add(p.Count); p.Add(v.P); n.Add(v.N); c.Add(colour(t)); }
        m.SetVertices(p); m.SetNormals(n); m.SetColors(c); m.SetTriangles(q, 0); return m;
    }
}
