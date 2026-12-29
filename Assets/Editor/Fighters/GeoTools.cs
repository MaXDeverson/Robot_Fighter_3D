using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Triangles prepared for ray casts and nearest-point searches.</summary>
public sealed class Surf
{
    public struct Near { public bool Ok; public Vector3 P, N; public float D; public int Tri; public Vector3 Bary; }

    public readonly Geo G; private readonly Vector3[] _a, _b, _c; private readonly Dictionary<(int, int, int), List<int>> _grid = new Dictionary<(int, int, int), List<int>>();
    private const float Cell = 0.03f;

    public Surf(Geo g)
    {
        G = g; int n = g.Tris; _a = new Vector3[n]; _b = new Vector3[n]; _c = new Vector3[n];
        for (int t = 0; t < n; t++)
        {
            Vector3 a = _a[t] = g.V[g.T[t * 3]].P, b = _b[t] = g.V[g.T[t * 3 + 1]].P, c = _c[t] = g.V[g.T[t * 3 + 2]].P;
            Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
            for (int x = I(lo.x); x <= I(hi.x); x++) for (int y = I(lo.y); y <= I(hi.y); y++) for (int z = I(lo.z); z <= I(hi.z); z++)
                    {
                        if (!_grid.TryGetValue((x, y, z), out var l)) _grid[(x, y, z)] = l = new List<int>(); l.Add(t);
                    }
        }
    }
    private static int I(float v) => Mathf.FloorToInt(v / Cell);

    /// <summary>First hit (or the last one) of the ray.</summary>
    public bool Ray(Vector3 o, Vector3 d, out float best, out int tri, out Vector3 bary, bool farthest = false)
    {
        best = farthest ? -1 : float.MaxValue; tri = -1; bary = default;
        for (int t = 0; t < _a.Length; t++)
        {
            Vector3 e1 = _b[t] - _a[t], e2 = _c[t] - _a[t], p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-12f) continue;
            float inv = 1f / det; Vector3 s = o - _a[t]; float u = Vector3.Dot(s, p) * inv; if (u < -1e-4f || u > 1.0001f) continue;
            Vector3 q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q) * inv; if (v < -1e-4f || u + v > 1.0001f) continue;
            float k = Vector3.Dot(e2, q) * inv; if (k < 1e-5f) continue;
            if (farthest ? k > best : k < best) { best = k; tri = t; bary = new Vector3(1 - u - v, u, v); }
        }
        return tri >= 0;
    }

    public Geo.Vert At(int tri, Vector3 bary)
    {
        Geo.Vert a = G.V[G.T[tri * 3]], b = G.V[G.T[tri * 3 + 1]], c = G.V[G.T[tri * 3 + 2]];
        float bc = bary.y + bary.z;
        return bc < 1e-6f ? a : Geo.Vert.Lerp(a, Geo.Vert.Lerp(b, c, bary.z / bc), bc);
    }

    public Near Nearest(Vector3 p, float max = 0.2f)
    {
        var r = new Near { D = max }; int cx = I(p.x), cy = I(p.y), cz = I(p.z); float best = max; int rings = Mathf.CeilToInt(max / Cell);
        for (int ring = 0; ring <= rings; ring++)
        {
            if (r.Ok && (ring - 1) * Cell > best) break;
            for (int x = -ring; x <= ring; x++) for (int y = -ring; y <= ring; y++) for (int z = -ring; z <= ring; z++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Max(Mathf.Abs(y), Mathf.Abs(z))) != ring) continue;
                        if (!_grid.TryGetValue((cx + x, cy + y, cz + z), out var l)) continue;
                        foreach (int t in l)
                        {
                            Vector3 bc = Closest(p, _a[t], _b[t], _c[t]); Vector3 q = _a[t] * bc.x + _b[t] * bc.y + _c[t] * bc.z; float d = (p - q).magnitude;
                            if (d < best) { best = d; r.Ok = true; r.P = q; r.Tri = t; r.Bary = bc; }
                        }
                    }
        }
        if (!r.Ok) return r;
        int i = r.Tri * 3; r.N = (G.V[G.T[i]].N * r.Bary.x + G.V[G.T[i + 1]].N * r.Bary.y + G.V[G.T[i + 2]].N * r.Bary.z).normalized;
        r.D = best * (Vector3.Dot(p - r.P, r.N) < 0 ? -1 : 1);
        return r;
    }

    /// <summary>Barycentric coordinates of the triangle point nearest to p.</summary>
    private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return new Vector3(1, 0, 0);
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return new Vector3(0, 1, 0);
        float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) { float v = d1 / (d1 - d3); return new Vector3(1 - v, v, 0); }
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return new Vector3(0, 0, 1);
        float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) { float w = d2 / (d2 - d6); return new Vector3(1 - w, 0, w); }
        float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) { float w = (d4 - d3) / (d4 - d3 + (d5 - d6)); return new Vector3(0, 1 - w, w); }
        float den = 1f / (va + vb + vc); float V = vb * den, W = vc * den; return new Vector3(1 - V - W, V, W);
    }
}

/// <summary>Tailoring: everything that makes new parts or fits parts to each other.</summary>
public static class GeoTools
{
    public static float Step(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

    // ------------------------------------------------------------------------------------------------ halves

    /// <summary>Keeps the left half (x below 0) and adds its reflection: both sides become equal and clean.</summary>
    public static Geo Symmetric(Geo g)
    {
        var s = g.Copy();
        for (int i = 0; i < s.V.Count; i++) { Geo.Vert v = s.V[i]; if (Mathf.Abs(v.P.x) < 0.0015f) { v.P.x = 0; s.V[i] = v; } }
        s = s.Clip(v => -v.P.x); s = DropSlivers(s);
        for (int i = 0; i < s.V.Count; i++)
        {
            Geo.Vert v = s.V[i]; if (Mathf.Abs(v.P.x) > 1e-5f) continue;
            v.P.x = 0; v.O.x = 0; v.N.x = 0; v.N.Normalize(); v.W = Geo.Weights.Lerp(v.W, Swap(v.W), 0.5f); s.V[i] = v;
        }
        return s.Add(Reflect(s));
    }

    public static Geo Reflect(Geo g)
    {
        var r = new Geo();
        foreach (Geo.Vert o in g.V) { Geo.Vert v = o; v.P.x = -v.P.x; v.N.x = -v.N.x; v.O.x = -v.O.x; v.W = Swap(v.W); r.V.Add(v); }
        for (int t = 0; t < g.Tris; t++) { r.T.Add(g.T[t * 3]); r.T.Add(g.T[t * 3 + 2]); r.T.Add(g.T[t * 3 + 1]); r.Zone.Add(g.Zone[t]); }
        return r;
    }

    private static int[] _swap;
    private static Geo.Weights Swap(Geo.Weights w)
    {
        var sk = FighterSkeleton.Common;
        if (_swap == null || _swap.Length != sk.Names.Count)
        {
            _swap = new int[sk.Names.Count];
            for (int i = 0; i < _swap.Length; i++)
            {
                string n = sk.Names[i], m = n.Contains(" L ") ? n.Replace(" L ", " R ") : n.Contains(" R ") ? n.Replace(" R ", " L ") : n;
                int k = sk.Index(m); _swap[i] = k < 0 ? i : k;
            }
        }
        w.B0 = _swap[w.B0]; w.B1 = _swap[w.B1]; w.B2 = _swap[w.B2]; w.B3 = _swap[w.B3]; return w;
    }

    public static Geo DropSlivers(Geo g) => g.Take(t =>
    {
        Vector3 a = g.V[g.T[t * 3]].P, b = g.V[g.T[t * 3 + 1]].P, c = g.V[g.T[t * 3 + 2]].P;
        return Vector3.Cross(b - a, c - a).sqrMagnitude > 1e-14f;
    });

    // ------------------------------------------------------------------------------------------------ joining

    /// <summary>
    /// Cuts both pieces with a plane and fits the edge of the upper one to the edge of the lower one (neck, wrist): same outline, same normals.
    /// The upper piece goes a little inside the lower one so that no gap can open.
    /// </summary>
    public static void Join(ref Geo upper, ref Geo lower, Vector3 o, Vector3 up, float blend = 0.045f, float overlap = 0.008f, Func<Geo.Vert, bool> only = null)
    {
        up.Normalize(); Vector3 fx = Vector3.Cross(up, Vector3.forward).normalized, fy = Vector3.Cross(fx, up);
        float D(Vector3 p) => Vector3.Dot(p - o, up);
        const int N = 90;
        float[] Radii(Geo g)
        {
            var r = new float[N]; var w = new float[N];
            void Hit(Vector3 p) { Vector3 q = p - o; float x = Vector3.Dot(q, fx), y = Vector3.Dot(q, fy), a = Mathf.Repeat(Mathf.Atan2(y, x) / (2 * Mathf.PI), 1f) * N; int i = (int)a % N; r[i] += Mathf.Sqrt(x * x + y * y); w[i]++; }
            for (int t = 0; t < g.Tris; t++)
            {
                var pts = new List<Vector3>();
                for (int k = 0; k < 3; k++)
                {
                    Geo.Vert va = g.V[g.T[t * 3 + k]], vb = g.V[g.T[t * 3 + (k + 1) % 3]]; if (only != null && !only(va)) continue;
                    float a = D(va.P), b = D(vb.P); if (a > 0 == b > 0) continue; pts.Add(Vector3.Lerp(va.P, vb.P, a / (a - b)));
                }
                if (pts.Count == 2) for (int k = 0; k <= 8; k++) Hit(Vector3.Lerp(pts[0], pts[1], k / 8f));
            }
            for (int i = 0; i < N; i++) if (w[i] > 0) r[i] /= w[i];
            for (int i = 0; i < N; i++) if (w[i] == 0) { int a = i, b = i; while (w[(a + N) % N] == 0 && i - a < N) a--; while (w[b % N] == 0 && b - i < N) b++; r[i] = Mathf.Lerp(r[(a + N) % N], r[b % N], (i - a) / (float)(b - a)); }
            return r;
        }
        float At(float[] r, Vector3 p) { Vector3 q = p - o; float a = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(q, fy), Vector3.Dot(q, fx)) / (2 * Mathf.PI), 1f) * N - 0.5f; int i = Mathf.FloorToInt(a); float f = a - i; return Mathf.Lerp(r[(i + N) % N], r[(i + 1) % N], f); }

        float[] ru = Radii(upper), rl = Radii(lower);
        upper = upper.Clip(v => D(v.P) + overlap);
        lower = lower.Clip(v => only != null && !only(v) ? 1 : -D(v.P));
        var edge = new Surf(lower);
        for (int i = 0; i < upper.V.Count; i++)
        {
            Geo.Vert v = upper.V[i]; float d = D(v.P); float reach = only == null ? Mathf.Lerp(blend, 0.010f, Step(0.030f, 0.055f, v.P.z)) : blend; if (d > reach) continue;
            float k = 1 - Step(0, reach, d);
            Vector3 axis = o + up * d, q = v.P - axis; float want = At(rl, v.P) / Mathf.Max(0.001f, At(ru, v.P));
            float inside = d <= 0 ? 1 - 0.02f * Mathf.Clamp01(-d / 0.004f) : 1;
            v.P = axis + q * Mathf.Lerp(1, want, k) * inside;
            Surf.Near near = edge.Nearest(v.P, 0.05f);
            if (near.Ok) v.N = Vector3.Slerp(v.N, near.N, k).normalized;
            v.Seam = Mathf.Max(v.Seam, 1 - Step(0, reach * 0.9f, Mathf.Abs(d)));
            upper.V[i] = v;
        }
        for (int i = 0; i < lower.V.Count; i++) { Geo.Vert v = lower.V[i]; if (only != null && !only(v)) continue; float d = -D(v.P); if (d < blend) { v.Seam = Mathf.Max(v.Seam, 1 - Step(0, blend * 0.9f, d)); lower.V[i] = v; } }
        if (only == null) { Vector3 fwd = Vector3.ProjectOnPlane(Vector3.forward, up).normalized; Sink(lower, upper, 0.003f, 0.030f, v => Vector3.Dot(v.P - o, fwd) > 0.020f && D(v.P) > -0.045f); }
    }

    /// <summary>Smooths the surface where the weight is above zero (bumps of a shaved beard and the like).</summary>
    public static Geo Relax(Geo g, Func<Geo.Vert, float> weight, int rounds)
    {
        Vector3[] was = g.SmoothNormals(); var groups = Groups(g); var of = new int[g.V.Count]; for (int i = 0; i < groups.Count; i++) foreach (int k in groups[i]) of[k] = i;
        var next = new HashSet<int>[groups.Count]; for (int i = 0; i < next.Length; i++) next[i] = new HashSet<int>();
        for (int t = 0; t < g.Tris; t++) for (int k = 0; k < 3; k++) { int a = of[g.T[t * 3 + k]], b = of[g.T[t * 3 + (k + 1) % 3]]; if (a != b) { next[a].Add(b); next[b].Add(a); } }
        var p = groups.Select(q => g.V[q[0]].P).ToArray(); var w = groups.Select(q => q.Max(i => weight(g.V[i]))).ToArray();
        for (int r = 0; r < rounds; r++) { var q = (Vector3[])p.Clone(); for (int i = 0; i < p.Length; i++) { if (w[i] <= 0 || next[i].Count == 0) continue; Vector3 m = Vector3.zero; foreach (int k in next[i]) m += p[k]; q[i] = Vector3.Lerp(p[i], m / next[i].Count, w[i] * 0.6f); } p = q; }
        for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; v.P = p[of[i]]; g.V[i] = v; }
        g.TurnNormals(was); return g;
    }

    /// <summary>Splits every edge that passes the test; neighbours are split along, so no cracks appear.</summary>
    public static Geo Refine(Geo g, Func<Vector3, Vector3, bool> split)
    {
        var r = new Geo(); r.V.AddRange(g.V); var mid = new Dictionary<(int, int), int>();
        int Mid(int a, int b) { var k = a < b ? (a, b) : (b, a); if (!mid.TryGetValue(k, out int m)) { m = r.V.Count; mid[k] = m; r.V.Add(Geo.Vert.Lerp(g.V[k.Item1], g.V[k.Item2], 0.5f)); } return m; }
        void Tri(int a, int b, int c, int z) { r.T.Add(a); r.T.Add(b); r.T.Add(c); r.Zone.Add(z); }
        for (int t = 0; t < g.Tris; t++)
        {
            int a = g.T[t * 3], b = g.T[t * 3 + 1], c = g.T[t * 3 + 2], z = g.Zone[t]; Vector3 A = g.V[a].P, B = g.V[b].P, C = g.V[c].P; bool ab = split(A, B) || split(B, A), bc = split(B, C) || split(C, B), ca = split(C, A) || split(A, C); int n = (ab ? 1 : 0) + (bc ? 1 : 0) + (ca ? 1 : 0);
            if (n == 0) { Tri(a, b, c, z); continue; }
            if (n == 3) { int x = Mid(a, b), y = Mid(b, c), w = Mid(c, a); Tri(a, x, w, z); Tri(x, b, y, z); Tri(w, y, c, z); Tri(x, y, w, z); continue; }
            while (!(n == 1 ? ab : ab && bc)) { (a, b, c) = (b, c, a); (ab, bc, ca) = (bc, ca, ab); }
            if (n == 1) { int x = Mid(a, b); Tri(a, x, c, z); Tri(x, b, c, z); } else { int x = Mid(a, b), y = Mid(b, c); Tri(x, b, y, z); Tri(a, x, y, z); Tri(a, y, c, z); }
        }
        return r;
    }

    // ------------------------------------------------------------------------------------------------ clothes

    /// <summary>Pushes the cloth out of the body so that at least "gap" metres stay between them.</summary>
    public static Geo Dress(Geo cloth, Geo body, float gap, int rounds = 3)
    {
        var s = new Surf(body); Vector3[] was = cloth.SmoothNormals(); var groups = Groups(cloth);
        for (int r = 0; r < rounds; r++)
        {
            var move = new Vector3[cloth.V.Count];
            Parallel.For(0, cloth.V.Count, i =>
            {
                Surf.Near n = s.Nearest(cloth.V[i].P, 0.12f); if (!n.Ok) return;
                // beside an open edge of the body there is nothing to be pushed out of
                Vector3 q = cloth.V[i].P - n.P; if (q.magnitude > 0.002f && Mathf.Abs(Vector3.Dot(q, n.N)) < 0.6f * q.magnitude) return;
                if (n.D < gap && Vector3.Dot(n.N, was[i]) > -0.3f) move[i] = n.N * (gap - n.D);
            });
            foreach (var g in groups) { Vector3 m = Vector3.zero; foreach (int i in g) if (move[i].sqrMagnitude > m.sqrMagnitude) m = move[i]; foreach (int i in g) { Geo.Vert v = cloth.V[i]; v.P += m; cloth.V[i] = v; } }
        }
        cloth.TurnNormals(was); return cloth;
    }

    /// <summary>Removes the parts of the body that lie well under the cloth and pulls the rest near the border inwards.</summary>
    public static Geo Tuck(Geo body, Geo cloth, float reach = 0.05f, float pull = 0.006f, float margin = 0.03f, Func<Geo.Vert, bool> only = null)
    {
        var s = new Surf(cloth); var hidden = new float[body.V.Count];
        Parallel.For(0, body.V.Count, i =>
        {
            Geo.Vert v = body.V[i]; if (only != null && !only(v)) return;
            // under the cloth: whichever way one looks out of the body, there is cloth in front
            Vector3 a = Vector3.Cross(v.N, Mathf.Abs(v.N.y) < 0.9f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(v.N, a);
            for (int k = 0; k < 5; k++) { Vector3 d = (v.N + (k == 1 ? a : k == 2 ? -a : k == 3 ? b : k == 4 ? -b : Vector3.zero) * 0.55f).normalized; if (!s.Ray(v.P - v.N * 0.004f, d, out float t, out _, out _) || t > reach) return; }
            hidden[i] = 1;
        });
        // distance of hidden vertices to the visible ones decides what may go
        var seen = new List<Vector3>(); for (int i = 0; i < hidden.Length; i++) if (hidden[i] < 1) seen.Add(body.V[i].P);
        var far = new float[hidden.Length];
        Parallel.For(0, hidden.Length, i => { if (hidden[i] < 1) return; float d = 9; Vector3 p = body.V[i].P; foreach (Vector3 q in seen) d = Mathf.Min(d, (p - q).sqrMagnitude); far[i] = Mathf.Sqrt(d); });
        Vector3[] sm = body.SmoothNormals();
        for (int i = 0; i < hidden.Length; i++) if (hidden[i] > 0) { Geo.Vert v = body.V[i]; v.P -= sm[i] * pull * Step(0, 0.015f, far[i]); body.V[i] = v; }
        return body.Take(t => far[body.T[t * 3]] < margin || far[body.T[t * 3 + 1]] < margin || far[body.T[t * 3 + 2]] < margin);
    }

    /// <summary>Presses the body below the cloth wherever cloth lies over it, so that no skin cuts through a coarse sleeve or vest.</summary>
    public static Geo Sink(Geo body, Geo cloth, float below = 0.006f, float reach = 0.035f, Func<Geo.Vert, bool> only = null)
    {
        var s = new Surf(cloth); var rim = new HashSet<(int, int, int)>(); foreach (var (a, b) in cloth.Rims()) { rim.Add(Geo.Key(cloth.V[a].P)); rim.Add(Geo.Key(cloth.V[b].P)); }
        Vector3[] was = body.SmoothNormals(); var groups = Groups(body); var move = new Vector3[groups.Count];
        Parallel.For(0, groups.Count, i =>
        {
            Geo.Vert v = body.V[groups[i][0]]; if (only != null && !only(v)) return; Surf.Near n = s.Nearest(v.P, reach); if (!n.Ok || Vector3.Dot(n.N, was[groups[i][0]]) < 0.2f) return;
            // the border of the cloth itself is no cover
            float edge = 0; for (int k = 0; k < 3; k++) if (rim.Contains(Geo.Key(cloth.V[cloth.T[n.Tri * 3 + k]].P))) edge += k == 0 ? n.Bary.x : k == 1 ? n.Bary.y : n.Bary.z; if (edge > 0.97f) return; Vector3 q = v.P - n.P; if (q.magnitude > 0.002f && Mathf.Abs(Vector3.Dot(q, n.N)) < 0.6f * q.magnitude) return;
            if (n.D > -below) move[i] = -n.N * (below + n.D);
        });
        for (int i = 0; i < groups.Count; i++) if (move[i] != Vector3.zero) foreach (int k in groups[i]) { Geo.Vert v = body.V[k]; v.P += move[i]; body.V[k] = v; }
        body.TurnNormals(was); return body;
    }

    public static List<List<int>> Groups(Geo g)
    {
        var d = new Dictionary<(int, int, int), List<int>>();
        for (int i = 0; i < g.V.Count; i++) { var k = Geo.Key(g.V[i].P); if (!d.TryGetValue(k, out var l)) d[k] = l = new List<int>(); l.Add(i); }
        return d.Values.ToList();
    }

    /// <summary>Lifts the surface along its normals and closes the open edges with a rim, so that a painted area becomes real cloth.</summary>
    public static Geo Shell(Geo skin, Func<Geo.Vert, float> lift, float rim, int zone, int rimZone)
    {
        var g = skin.Copy(); Vector3[] n = g.SmoothNormals();
        for (int i = 0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; v.P += n[i] * lift(v); g.V[i] = v; }
        g.RecalcNormals(); g.SetZone(zone);
        return Rim(g, rim, rimZone, n);
    }

    /// <summary>Puts open edges into the order in which they follow each other; "start" marks the first one of every line.</summary>
    public static List<(int a, int b, bool start)> Loops(Geo g, List<(int a, int b)> edges)
    {
        var from = new Dictionary<(int, int, int), List<int>>(); for (int i = 0; i < edges.Count; i++) { var k = Geo.Key(g.V[edges[i].a].P); if (!from.TryGetValue(k, out var l)) from[k] = l = new List<int>(); l.Add(i); }
        var ends = new HashSet<(int, int, int)>(edges.Select(e => Geo.Key(g.V[e.b].P))); var used = new bool[edges.Count]; var r = new List<(int, int, bool)>();
        void Follow(int i) { bool start = true; while (i >= 0) { used[i] = true; r.Add((edges[i].a, edges[i].b, start)); start = false; int n = -1; if (from.TryGetValue(Geo.Key(g.V[edges[i].b].P), out var l)) foreach (int k in l) if (!used[k]) { n = k; break; } i = n; } }
        for (int i = 0; i < edges.Count; i++) if (!used[i] && !ends.Contains(Geo.Key(g.V[edges[i].a].P))) Follow(i);      // open lines first
        for (int i = 0; i < edges.Count; i++) if (!used[i]) Follow(i);
        return r;
    }

    /// <summary>Folds the open edges inwards by "depth".</summary>
    public static Geo Rim(Geo g, float depth, int zone, Vector3[] inward = null, Func<Vector3, bool> only = null)
    {
        inward ??= g.SmoothNormals(); var rims = Loops(g, only == null ? g.Rims() : g.Rims().Where(e => only(g.V[e.a].P) && only(g.V[e.b].P)).Select(e => (e.a, e.b)).ToList()); int V0 = g.V.Count; float along = 0; int row = 0;
        foreach (var (a, b, start) in rims)
        {
            if (start || along > 0.8f) { along = 0; row++; }
            Geo.Vert va = g.V[a], vb = g.V[b]; Vector3 na = inward[a], nb = inward[b], outN = Vector3.Cross(vb.P - va.P, na).normalized; float len = (vb.P - va.P).magnitude;
            Geo.Vert Make(Geo.Vert v, Vector3 n, float d, float u) { v.P -= n * (depth * d); v.N = -outN; v.Src = -1; v.Uv = new Vector2(u, depth * d + row * 0.05f); v.Q = new Vector4(u, d, row, 0); return v; }
            int k = g.V.Count; g.V.Add(Make(va, na, 0, along)); g.V.Add(Make(vb, nb, 0, along + len)); g.V.Add(Make(va, na, 1, along)); g.V.Add(Make(vb, nb, 1, along + len));
            // b → a on the rim keeps the outside on the same side
            g.T.AddRange(new[] { k + 1, k, k + 2, k + 1, k + 2, k + 3 }); g.Zone.Add(zone); g.Zone.Add(zone);
            along += len;
        }
        // smooth normals along the rim
        var sum = new Dictionary<(int, int, int), Vector3>();
        for (int i = V0; i < g.V.Count; i++) { var key = Geo.Key(g.V[i].P); sum.TryGetValue(key, out Vector3 s); sum[key] = s + g.V[i].N; }
        for (int i = V0; i < g.V.Count; i++) { Geo.Vert v = g.V[i]; Vector3 s = sum[Geo.Key(v.P)]; if (s.sqrMagnitude > 1e-6f) v.N = s.normalized; g.V[i] = v; }
        return g;
    }

    // ------------------------------------------------------------------------------------------------ bands, strips, tubes

    /// <summary>
    /// A band around a limb, the head or the waist. "profile" goes across the band: x = metres along the axis, y = metres above the surface.
    /// Q: x = angle 0..1 (0 = front), y = across 0..1.
    /// </summary>
    public static Geo Band(Surf on, Vector3 centre, Vector3 axis, Vector3 front, IList<Vector2> profile, int around, int zone, Func<Vector3, Geo.Weights> weights = null, float smooth = 2, Func<float, float> wave = null, float reach = 0.5f)
    {
        axis.Normalize(); front = Vector3.ProjectOnPlane(front, axis).normalized; Vector3 side = Vector3.Cross(axis, front);
        var g = new Geo(); int m = profile.Count; var rad = new float[m, around]; var hit = new Geo.Vert[m, around]; float across = 0; var acc = new float[m];
        for (int j = 1; j < m; j++) { across += (profile[j] - profile[j - 1]).magnitude; acc[j] = across; }
        for (int j = 0; j < m; j++)
            for (int i = 0; i < around; i++)
            {
                float a = i * 2 * Mathf.PI / around; Vector3 d = front * Mathf.Cos(a) + side * Mathf.Sin(a), o = centre + axis * (profile[j].x + (wave?.Invoke(i / (float)around) ?? 0));
                if (on.Ray(o + d * reach, -d, out float t, out int tri, out Vector3 bc)) { rad[j, i] = reach - t; hit[j, i] = on.At(tri, bc); }
                else rad[j, i] = -1;
            }
        // a row that lies on nothing (the body below has been cut away) follows its neighbour
        for (int j = 0; j < m; j++) { bool Empty(int r) { for (int i = 0; i < around; i++) if (rad[r, i] >= 0) return false; return true; } if (!Empty(j)) continue; for (int k = 1; k < m; k++) { int q = j - k >= 0 && !Empty(j - k) ? j - k : j + k < m && !Empty(j + k) ? j + k : -1; if (q < 0) continue; for (int i = 0; i < around; i++) { rad[j, i] = rad[q, i]; hit[j, i] = hit[q, i]; } break; } }
        // holes and small dents disappear: the band is tight cloth, not paint
        for (int j = 0; j < m; j++)
        {
            for (int i = 0; i < around; i++) if (rad[j, i] < 0) { int l = i, r = i; while (rad[j, (l + around) % around] < 0 && i - l < around) l--; while (rad[j, r % around] < 0 && r - i < around) r++; rad[j, i] = Mathf.Max(0.01f, Mathf.Lerp(rad[j, (l + around) % around], rad[j, r % around], r == l ? 0 : (i - l) / (float)(r - l))); hit[j, i] = hit[j, (l + around) % around]; }
            for (int k = 0; k < smooth; k++) { var c = new float[around]; for (int i = 0; i < around; i++) c[i] = Mathf.Max(rad[j, i], (rad[j, (i + around - 1) % around] + rad[j, (i + 1) % around]) * 0.5f); for (int i = 0; i < around; i++) rad[j, i] = c[i]; }
        }
        float mid = 0; for (int i = 0; i < around; i++) mid += rad[m / 2, i]; mid /= around;
        for (int j = 0; j < m; j++) for (int i = 0; i <= around; i++)
            {
                int q = i % around; float a = q * 2 * Mathf.PI / around; Vector3 d = front * Mathf.Cos(a) + side * Mathf.Sin(a);
                Vector3 p = centre + axis * (profile[j].x + (wave?.Invoke(q / (float)around) ?? 0)) + d * (rad[j, q] + profile[j].y);
                g.V.Add(new Geo.Vert { P = p, O = p, N = d, Src = -1, Uv = new Vector2(i * 2 * Mathf.PI * mid / around, acc[j]), Q = new Vector4(i / (float)around, across > 0 ? acc[j] / across : 0, 0, 0), W = weights != null ? weights(p) : hit[j, q].W });
            }
        for (int j = 0; j < m - 1; j++) for (int i = 0; i < around; i++)
            {
                int a = j * (around + 1) + i, b = a + 1, c = a + around + 1, e = c + 1;
                g.T.AddRange(new[] { a, c, b, b, c, e }); g.Zone.Add(zone); g.Zone.Add(zone);
            }
        Outward(g, centre, axis); return g.RecalcNormals();
    }

    /// <summary>Turns all triangles so that they look away from the axis.</summary>
    private static void Outward(Geo g, Vector3 centre, Vector3 axis)
    {
        float s = 0;
        for (int t = 0; t < g.Tris; t++) { Vector3 a = g.V[g.T[t * 3]].P, b = g.V[g.T[t * 3 + 1]].P, c = g.V[g.T[t * 3 + 2]].P, r = Vector3.ProjectOnPlane((a + b + c) / 3 - centre, axis); s += Vector3.Dot(Vector3.Cross(b - a, c - a), r); }
        if (s < 0) Flip(g);
    }
    public static Geo Flip(Geo g) { for (int t = 0; t < g.Tris; t++) (g.T[t * 3 + 1], g.T[t * 3 + 2]) = (g.T[t * 3 + 2], g.T[t * 3 + 1]); return g; }

    /// <summary>A two-sided cloth strip along a line. Q: x = along 0..1, y = across 0..1, z = side of the cloth.</summary>
    public static Geo Strip(IList<Vector3> line, Func<float, float> width, Func<float, Vector3> across, int zone, Func<float, Geo.Weights> weights, float thick = 0.0015f, int cols = 2)
    {
        var g = new Geo(); int n = line.Count; var len = new float[n]; for (int i = 1; i < n; i++) len[i] = len[i - 1] + (line[i] - line[i - 1]).magnitude; float all = len[n - 1];
        for (int side = 0; side < 2; side++)
        {
            int k0 = g.V.Count;
            for (int i = 0; i < n; i++)
            {
                float u = len[i] / all; Vector3 dir = (line[Mathf.Min(n - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized, ac = Vector3.ProjectOnPlane(across(u), dir).normalized, nn = Vector3.Cross(dir, ac) * (side == 0 ? 1 : -1); float w = width(u);
                for (int c = 0; c <= cols; c++)
                {
                    float v = c / (float)cols; Vector3 p = line[i] + ac * ((v - 0.5f) * w) + nn * (thick * 0.5f * (v > 0.01f && v < 0.99f ? 1 : 0.2f));
                    g.V.Add(new Geo.Vert { P = p, O = p, N = nn, Src = -1, Uv = new Vector2((v - 0.5f) * w * (side == 0 ? 1 : -1), len[i]), Q = new Vector4(u, v, side, 0), W = weights(u) });
                }
            }
            for (int i = 0; i < n - 1; i++) for (int c = 0; c < cols; c++)
                {
                    int a = k0 + i * (cols + 1) + c, b = a + 1, d = a + cols + 1, e = d + 1;
                    Vector3 nn = Vector3.Cross(g.V[b].P - g.V[a].P, g.V[d].P - g.V[a].P);
                    if (Vector3.Dot(nn, g.V[a].N) > 0) g.T.AddRange(new[] { a, b, d, b, e, d }); else g.T.AddRange(new[] { a, d, b, b, d, e });
                    g.Zone.Add(zone); g.Zone.Add(zone);
                }
        }
        return g;
    }

    /// <summary>A tube along a line with an elliptic section. Q: x = along, y = around, z = tag.</summary>
    public static Geo Tube(IList<Vector3> line, Func<float, Vector2> size, Vector3 up, int sides, int zone, Func<float, Geo.Weights> weights, float tag = 0, bool closed = false, bool caps = true)
    {
        var g = new Geo(); int n = line.Count; var len = new float[n]; for (int i = 1; i < n; i++) len[i] = len[i - 1] + (line[i] - line[i - 1]).magnitude; float all = Mathf.Max(1e-5f, len[n - 1]);
        Vector3 bend = up; float girth = 0; for (int i = 0; i < n; i++) { Vector2 s = size(len[i] / all); girth = Mathf.Max(girth, Mathf.PI * (s.x + s.y) * 0.5f); }
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = closed && (i == 0 || i == n - 1) ? (line[1] - line[n - 2]).normalized : (line[Mathf.Min(n - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
            bend = Vector3.ProjectOnPlane(bend, dir).normalized; Vector3 sd = Vector3.Cross(dir, bend); float u = len[i] / all; Vector2 s = size(u) * 0.5f;
            for (int k = 0; k <= sides; k++)
            {
                float a = k * 2 * Mathf.PI / sides; Vector3 r = sd * (Mathf.Cos(a) * s.x) + bend * (Mathf.Sin(a) * s.y), nn = sd * (Mathf.Cos(a) / Mathf.Max(1e-4f, s.x)) + bend * (Mathf.Sin(a) / Mathf.Max(1e-4f, s.y));
                g.V.Add(new Geo.Vert { P = line[i] + r, O = line[i] + r, N = nn.normalized, Src = -1, Uv = new Vector2(k / (float)sides * girth, len[i]), Q = new Vector4(u, k / (float)sides, tag, 0), W = weights(u) });
            }
        }
        for (int i = 0; i < n - 1; i++) for (int k = 0; k < sides; k++)
            {
                int a = i * (sides + 1) + k, b = a + 1, c = a + sides + 1, e = c + 1;
                g.T.AddRange(new[] { a, c, b, b, c, e }); g.Zone.Add(zone); g.Zone.Add(zone);
            }
        // the winding must follow the normals
        float sum = 0; for (int t = 0; t < g.Tris; t++) { Geo.Vert a = g.V[g.T[t * 3]], b = g.V[g.T[t * 3 + 1]], c = g.V[g.T[t * 3 + 2]]; sum += Vector3.Dot(Vector3.Cross(b.P - a.P, c.P - a.P), a.N + b.N + c.N); }
        if (sum < 0) Flip(g);
        return DropSlivers(g);
    }

    /// <summary>A closed soft body (bag, hood, pad): radii in metres, "shape" may move every point (unit sphere → offset). Q: x = angle 0..1 from the front, y = height 0..1.</summary>
    public static Geo Blob(Vector3 centre, Vector3 radii, int zone, Func<Vector3, Geo.Weights> weights, Func<Vector3, Vector3> shape = null, int around = 14, int rows = 7)
    {
        var g = new Geo(); float girth = Mathf.PI * (radii.x + radii.z), tall = Mathf.PI * radii.y;
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= around; i++)
            {
                float a = i % around * 2 * Mathf.PI / around, e = Mathf.PI * (j / (float)rows - 0.5f); var u = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)); Vector3 p = centre + Vector3.Scale(u, radii) + (shape?.Invoke(u) ?? Vector3.zero);
                g.V.Add(new Geo.Vert { P = p, O = p, N = u, Src = -1, Uv = new Vector2(i / (float)around * girth, j / (float)rows * tall), Q = new Vector4(i / (float)around, j / (float)rows, 0, 0), W = weights(p) });
            }
        for (int j = 0; j < rows; j++) for (int i = 0; i < around; i++) { int a = j * (around + 1) + i, b = a + 1, c = a + around + 1, d = c + 1; g.T.AddRange(new[] { a, b, c, b, d, c }); g.Zone.Add(zone); g.Zone.Add(zone); }
        g = DropSlivers(g); float s = 0; for (int t = 0; t < g.Tris; t++) { Vector3 a = g.V[g.T[t * 3]].P, b = g.V[g.T[t * 3 + 1]].P, c = g.V[g.T[t * 3 + 2]].P; s += Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3 - centre); }
        if (s < 0) Flip(g); return g.RecalcNormals();
    }

    /// <summary>A smooth line through the points.</summary>
    public static List<Vector3> Curve(IList<Vector3> p, int per)
    {
        var r = new List<Vector3>(); int n = p.Count;
        for (int i = 0; i < n - 1; i++)
        {
            Vector3 a = i > 0 ? p[i - 1] : p[0] * 2 - p[1], b = p[i], c = p[i + 1], d = i + 2 < n ? p[i + 2] : p[n - 1] * 2 - p[n - 2];
            for (int k = 0; k < per; k++) { float t = k / (float)per; r.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
        }
        r.Add(p[n - 1]); return r;
    }

    /// <summary>One lock of hair: starts in the skin, bends, ends in a point. Q: x = root 0..tip 1, y = around, z = random, w = kind.</summary>
    public static Geo Lock(Vector3 root, Vector3 dir, Vector3 bend, float length, float wide, float thick, Vector3 outward, int zone, Geo.Weights w, float random, int rings = 5, int sides = 5, Func<float, float> taper = null, Func<float, Geo.Weights> weights = null)
    {
        var line = new List<Vector3>(); for (int i = 0; i <= rings; i++) { float t = i / (float)rings; line.Add(root + dir * (length * t) + bend * (length * t * t)); }
        float Shape(float t) => taper != null ? taper(t) : Mathf.Pow(1 - t, 0.62f) * Mathf.Lerp(0.72f, 1, Step(0, 0.35f, t)) + 0.01f;
        Geo g = Tube(line, t => new Vector2(wide, thick) * Shape(t), outward, sides, zone, weights ?? (_ => w), random);
        return g;
    }
}
