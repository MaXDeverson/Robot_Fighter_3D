using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>One point of the fighter's skin or clothes that is being painted.</summary>
public struct Texel
{
    public Vector3 P, N;       // finished figure, rest pose
    public Vector3 O;          // same point on the common body: painting coordinates that do not depend on the figure
    public Vector2 Uv; public Vector4 Q;
    public int Src, Zone;
    public float Seam, Ppm, Ao;
    public Color C;            // colour of the source picture
    public float Shade;        // how much lighter or darker the source is painted here than its material on average (1 = average)
    /// <summary>Right side of the figure (seen from itself).</summary>
    public bool Right => O.x > 0;
}

/// <summary>What the painter answers.</summary>
public struct Pixel
{
    public Color A;            // colour
    public float Gloss, Metal, Skin, Glow;
    public float Bump;         // strength of the source normal map
    public float Height;       // own relief, metres
    public float Occlusion;    // how much of the baked shade is used
}
public delegate void Paint(in Texel t, ref Pixel p);

/// <summary>Soft shade from everything around, measured on many depth pictures of the finished figure.</summary>
public sealed class Shade
{
    private const int Dirs = 96, Res = 420; private readonly float[][] _map = new float[Dirs][], _hair = new float[Dirs][], _veil = new float[Dirs][]; private readonly Vector3[] _d = new Vector3[Dirs], _x = new Vector3[Dirs], _y = new Vector3[Dirs];
    private readonly float[][] _far = new float[Dirs][]; private readonly Vector3 _mid; private readonly float _k;

    public Shade(Geo g)
    {
        Bounds b = g.Box(); _mid = b.center; _k = Res * 0.49f / b.extents.magnitude;
        Parallel.For(0, Dirs, i =>
        {
            float y = 1 - (i + 0.5f) * 2f / Dirs, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996323f; Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            Vector3 x = Vector3.Cross(Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up, d).normalized, up = Vector3.Cross(d, x); _d[i] = d; _x[i] = x; _y[i] = up;
            var solid = new float[Res * Res]; var hair = new float[Res * Res]; for (int q = 0; q < solid.Length; q++) solid[q] = hair[q] = -99;
            for (int t = 0; t < g.Tris; t++)
            {
                float[] m = g.Zone[t] == Z.Hair || g.Zone[t] == Z.HairTie || g.Zone[t] == Z.Ribbon ? hair : solid;
                Vector3 A = To(g.V[g.T[t * 3]].P, i), B = To(g.V[g.T[t * 3 + 1]].P, i), C = To(g.V[g.T[t * 3 + 2]].P, i);
                float det = (B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x); if (Mathf.Abs(det) < 1e-5f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, Mathf.Min(B.x, C.x)))), x1 = Mathf.Min(Res - 1, Mathf.CeilToInt(Mathf.Max(A.x, Mathf.Max(B.x, C.x)))), y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, Mathf.Min(B.y, C.y)))), y1 = Mathf.Min(Res - 1, Mathf.CeilToInt(Mathf.Max(A.y, Mathf.Max(B.y, C.y))));
                float inv = 1 / det;
                for (int py = y0; py <= y1; py++) for (int px = x0; px <= x1; px++)
                    {
                        float fx = px + 0.5f - A.x, fy = py + 0.5f - A.y, w1 = (fx * (C.y - A.y) - fy * (C.x - A.x)) * inv, w2 = ((B.x - A.x) * fy - (B.y - A.y) * fx) * inv; if (w1 < -0.01f || w2 < -0.01f || w1 + w2 > 1.01f) continue;
                        float z = A.z + (B.z - A.z) * w1 + (C.z - A.z) * w2; int q = py * Res + px; if (z > m[q]) m[q] = z;
                    }
            }
            _map[i] = solid; _hair[i] = hair;
            // thin strands would draw stripes on the face: their shade is spread over the neighbourhood
            const int R = 5; var far = new float[Res * Res]; var row = new float[Res * Res]; var veil = new float[Res * Res]; for (int q = 0; q < far.Length; q++) far[q] = -99;
            for (int y2 = 0; y2 < Res; y2++) { float sum = 0; for (int x2 = -R; x2 < Res; x2++) { int a2 = x2 + R, b2 = x2 - R - 1; if (a2 < Res && hair[y2 * Res + a2] > -90) sum++; if (b2 >= 0 && hair[y2 * Res + b2] > -90) sum--; if (x2 >= 0) row[y2 * Res + x2] = sum / (2 * R + 1); } }
            for (int x2 = 0; x2 < Res; x2++) { float sum = 0; for (int y2 = -R; y2 < Res; y2++) { int a2 = y2 + R, b2 = y2 - R - 1; if (a2 < Res) sum += row[a2 * Res + x2]; if (b2 >= 0) sum -= row[b2 * Res + x2]; if (y2 >= 0) veil[y2 * Res + x2] = sum / (2 * R + 1); } }
            for (int y2 = 0; y2 < Res; y2++) for (int x2 = 0; x2 < Res; x2++) { float h = hair[y2 * Res + x2]; if (h <= -90) continue; for (int j = -R; j <= R; j += R) for (int k = -R; k <= R; k += R) { int X = x2 + k, Y = y2 + j; if (X >= 0 && Y >= 0 && X < Res && Y < Res && far[Y * Res + X] < h) far[Y * Res + X] = h; } }
            _veil[i] = veil; _far[i] = far;
        });
    }

    private Vector3 To(Vector3 p, int i) { p -= _mid; return new Vector3(Vector3.Dot(p, _x[i]) * _k + Res * 0.5f, Vector3.Dot(p, _y[i]) * _k + Res * 0.5f, Vector3.Dot(p, _d[i])); }

    /// <summary>1 = open, 0 = fully covered.</summary>
    public float At(Vector3 p, Vector3 n, bool strand = false)
    {
        p += n * 0.007f; float sum = 0, free = 0;
        for (int i = 0; i < Dirs; i++)
        {
            float w = n.x * _d[i].x + n.y * _d[i].y + n.z * _d[i].z; if (w <= 0.05f) continue; w *= 0.6f + 0.4f * _d[i].y;
            Vector3 q = To(p, i); int x = (int)q.x, y = (int)q.y; sum += w; if (x < 0 || y < 0 || x >= Res || y >= Res) { free += w; continue; }
            int at = y * Res + x; float over = (strand ? Mathf.Max(_map[i][at], _hair[i][at]) : _map[i][at]) - q.z, open = over < 0.007f ? 1 : 0.45f * GeoTools.Step(0.12f, 0.7f, over);
            if (!strand && _far[i][at] - q.z > 0.004f) open *= 1 - 0.62f * _veil[i][at]; free += w * open;
        }
        return sum > 0 ? free / sum : 1;
    }
}

/// <summary>Gives every island a place in one new picture and paints it texel by texel.</summary>
public sealed class FighterCanvas
{
    public const int Size = 2048;
    public Geo Out; public Color32[] Colour, Mask, Normal; public float Scale; public string Report;
    /// <summary>Which part (Z) is painted at a pixel, 0 = nothing.</summary>
    public byte[] Zones;
    /// <summary>Own limit for the neon rim at a point of the figure (1 = as usual, 0 = none).</summary>
    public Func<Geo.Vert, float> Open;
    /// <summary>Own shade of a point in the zones of VertexShade (1 = none, 0 = black).</summary>
    public Func<Geo.Vert, float> Dim;

    /// <summary>Pixels per source pixel (base models) or pixels per metre (own parts), by zone.</summary>
    public Func<int, bool, float> Density = (zone, own) => own ? 760 : zone == Z.Head || zone == Z.Ear || zone == Z.Eye ? 1.35f : 1.12f;
    /// <summary>Zones whose left and right copies share one place in the picture.</summary>
    public Func<int, bool> Shared = z => z == Z.Shoe || z == Z.Sole || z == Z.Boot || z == Z.Glove || z == Z.Strap || z == Z.StrapMetal || z == Z.Pad || z == Z.Belt || z == Z.Bracer || z == Z.Ear || z == Z.Hair;
    /// <summary>Zones where the soft shade is stored in the vertices (parts that share a place in the picture).</summary>
    public Func<int, bool> VertexShade = z => z == Z.Hair;

    private sealed class Isle { public int Id, Zone; public bool Own; public Vector2 Min, Max; public int Tris; public float K; public int X, Y, W, H; public Isle Same; public List<int> T = new List<int>(); public ulong[][] Bits; public float Area; }

    /// <summary>"around": parts that only give shade, they are not painted and not part of the model.</summary>
    public void Run(Geo g, Dictionary<int, Paint> paints, Paint finish = null, Geo around = null)
    {
        FighterParts.Load();
        double t0 = UnityEditor.EditorApplication.timeSinceStartup;
        List<Isle> isles = Islands(g);
        // equal islands of left and right
        var first = new List<Isle>();
        foreach (Isle s in isles)
        {
            if (Shared(s.Zone)) s.Same = first.FirstOrDefault(o => o.Zone == s.Zone && o.Own == s.Own && (o.Min - s.Min).magnitude < (s.Own ? 0.0005f : 0.003f) && (o.Max - s.Max).magnitude < (s.Own ? 0.0005f : 0.003f) && Mathf.Abs(o.Tris - s.Tris) <= 2 + s.Tris / 20);
            if (s.Same == null) first.Add(s);
        }
        float scale = 1.15f; first = first.OrderByDescending(s => s.Area).ToList();
        while (!Pack(g, first, scale)) { scale *= 0.965f; if (scale < 0.2f) throw new Exception("the parts do not fit into the picture"); }
        Scale = scale; double t1 = UnityEditor.EditorApplication.timeSinceStartup;

        // every island gets its own vertices
        Out = new Geo();
        foreach (Isle s in isles)
        {
            Isle at = s.Same ?? s; var map = new Dictionary<int, int>();
            foreach (int t in s.T)
            {
                for (int k = 0; k < 3; k++)
                {
                    int i = g.T[t * 3 + k];
                    if (!map.TryGetValue(i, out int j)) { Geo.Vert v = g.V[i]; j = Out.V.Count; map[i] = j; v.At = (new Vector2(at.X, at.Y) + (v.Uv - s.Min) * at.K * scale) / Size; v.Tint = new Color(1, 1, 1, 1); Out.V.Add(v); }
                    Out.T.Add(j);
                }
                Out.Zone.Add(s.Same == null ? g.Zone[t] : g.Zone[t] + 1000);          // +1000: already painted by the twin
            }
        }
        Tangents(Out);

        var shade = new Shade(around == null ? g : g.Copy().Add(around)); double t2 = UnityEditor.EditorApplication.timeSinceStartup;
        Colour = new Color32[Size * Size]; Mask = new Color32[Size * Size]; Normal = new Color32[Size * Size]; Zones = new byte[Size * Size]; var on = new bool[Size * Size]; var height = new float[Size * Size]; var tn = new Vector3[Size * Size];
        Geo o2 = Out; var means = new Dictionary<int, float>();
        foreach (var k in Out.Zone.Where(z => z < 1000).Distinct()) for (int s = 0; s < 4; s++) means[k * 8 + s] = Mathf.Max(0.02f, FighterParts.Lum(FighterParts.Mean(s, k)));
        Paint nothing = (in Texel t, ref Pixel p) => { };
        Parallel.For(0, Out.Tris, tri =>
        {
            int zone = o2.Zone[tri]; if (zone >= 1000) return;
            Geo.Vert A = o2.V[o2.T[tri * 3]], B = o2.V[o2.T[tri * 3 + 1]], C = o2.V[o2.T[tri * 3 + 2]]; Vector2 a = A.At * Size, b = B.At * Size, c = C.At * Size;
            float det = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (Mathf.Abs(det) < 1e-7f) return;
            float inv = 1 / det, len = Vector3.Cross(B.P - A.P, C.P - A.P).magnitude, ppm = len > 1e-10f ? Mathf.Sqrt(Mathf.Abs(det) / len) : 500;
            Paint paint = paints.TryGetValue(zone, out Paint own) ? own : nothing; int src = A.Src; float mean = src >= 0 ? means[zone * 8 + src] : 1; bool vs = VertexShade(zone);
            // half a pixel of tolerance at the border
            float e1 = 0.75f * (c - a).magnitude * Mathf.Abs(inv), e2 = 0.75f * (b - a).magnitude * Mathf.Abs(inv), e0 = 0.75f * (c - b).magnitude * Mathf.Abs(inv);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1)), x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1)), y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1)), y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float fx = x + 0.5f - a.x, fy = y + 0.5f - a.y, w1 = (fx * (c.y - a.y) - fy * (c.x - a.x)) * inv, w2 = ((b.x - a.x) * fy - (b.y - a.y) * fx) * inv, w0 = 1 - w1 - w2;
                    if (w1 < -e1 || w2 < -e2 || w0 < -e0) continue; int q = y * Size + x; bool inside = w1 >= -0.001f && w2 >= -0.001f && w0 >= -0.001f; if (!inside && on[q]) continue;
                    w1 = Mathf.Clamp01(w1); w2 = Mathf.Clamp01(w2); w0 = Mathf.Clamp01(w0); float ws = 1 / (w0 + w1 + w2); w0 *= ws; w1 *= ws; w2 *= ws;
                    var t = new Texel
                    {
                        P = A.P * w0 + B.P * w1 + C.P * w2, N = (A.N * w0 + B.N * w1 + C.N * w2).normalized, O = A.O * w0 + B.O * w1 + C.O * w2, Uv = A.Uv * w0 + B.Uv * w1 + C.Uv * w2, Q = A.Q * w0 + B.Q * w1 + C.Q * w2,
                        Src = src, Zone = zone, Seam = A.Seam * w0 + B.Seam * w1 + C.Seam * w2, Ppm = ppm, C = Color.gray, Shade = 1,
                    };
                    var p = new Pixel { Gloss = 0.3f, Bump = 1, Occlusion = 1 }; Vector3 nt = Vector3.forward;
                    if (src >= 0) { t.C = FighterRig.Sample(FighterParts.Colour[src], 1024, t.Uv.x, t.Uv.y); t.Shade = FighterParts.Lum(t.C) / mean; Color nn = FighterRig.Sample(FighterParts.Normal[src], 1024, t.Uv.x, t.Uv.y); nt = new Vector3(nn.r * 2 - 1, nn.g * 2 - 1, nn.b * 2 - 1); }
                    p.A = t.C; t.Ao = vs ? 1 : shade.At(t.P, t.N);
                    paint(in t, ref p); finish?.Invoke(in t, ref p);
                    nt = new Vector3(nt.x * p.Bump * (1 - t.Seam), nt.y * p.Bump * (1 - t.Seam), Mathf.Max(0.05f, nt.z));
                    height[q] = p.Height * ppm; tn[q] = nt.normalized;
                    Colour[q] = new Color(Mathf.Clamp01(p.A.r), Mathf.Clamp01(p.A.g), Mathf.Clamp01(p.A.b), 1); Mask[q] = new Color(Mathf.Clamp01(p.Metal), Mathf.Clamp01(p.Gloss), Mathf.Clamp01(p.Skin), Mathf.Clamp01(p.Glow)); on[q] = true; Zones[q] = (byte)zone;
                }
        });
        // relief → normals
        Parallel.For(1, Size - 1, y =>
        {
            for (int x = 1; x < Size - 1; x++)
            {
                int q = y * Size + x; if (!on[q]) continue; float h = height[q];
                float l = on[q - 1] ? height[q - 1] : h, r = on[q + 1] ? height[q + 1] : h, d = on[q - Size] ? height[q - Size] : h, u = on[q + Size] ? height[q + Size] : h;
                Vector3 n = tn[q]; n = new Vector3(n.x / n.z - (r - l) * 0.5f, n.y / n.z - (u - d) * 0.5f, 1).normalized; Normal[q] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
            }
        });
        // soft shade of shared parts
        var soft = new bool[o2.V.Count]; for (int tri = 0; tri < Out.Tris; tri++) if (VertexShade(o2.Zone[tri] % 1000)) for (int k = 0; k < 3; k++) soft[o2.T[tri * 3 + k]] = true;
        var tint = new Color[o2.V.Count]; Parallel.For(0, tint.Length, i => { Geo.Vert v = o2.V[i]; float s = shade.At(v.P, v.N, soft[i]), open = GeoTools.Step(0.30f, 0.72f, s) * (Open?.Invoke(v) ?? 1); if (soft[i] && Dim != null) s *= Dim(v); tint[i] = soft[i] ? new Color(s, s, s, open) : new Color(1, 1, 1, open); });
        for (int i = 0; i < tint.Length; i++) { Geo.Vert v = o2.V[i]; v.Tint = tint[i]; o2.V[i] = v; }
        double t3 = UnityEditor.EditorApplication.timeSinceStartup;
        Spread(Colour, on); Spread(Mask, on); Spread(Normal, on);
        for (int i = 0; i < Out.Zone.Count; i++) Out.Zone[i] %= 1000;
        double t4 = UnityEditor.EditorApplication.timeSinceStartup;
        Report = $"islands {isles.Count} ({first.Count} own), scale {scale:0.00}, tris {Out.Tris}, verts {Out.V.Count}; pack {t1 - t0:0.0}s shade {t2 - t1:0.0}s paint {t3 - t2:0.0}s spread {t4 - t3:0.0}s";
    }

    private List<Isle> Islands(Geo g)
    {
        int n = g.Tris; var up = Enumerable.Range(0, n).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        var at = new Dictionary<(int, int, int, int, int, int, int), int>(); var flip = new int[n];
        for (int t = 0; t < n; t++) { Vector2 a = g.V[g.T[t * 3]].Uv, b = g.V[g.T[t * 3 + 1]].Uv, c = g.V[g.T[t * 3 + 2]].Uv; flip[t] = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) > 0 ? 1 : 0; }
        for (int t = 0; t < n; t++) for (int k = 0; k < 3; k++)
            {
                Geo.Vert v = g.V[g.T[t * 3 + k]]; var p = Geo.Key(v.P, 0.0002f); float uk = v.Src < 0 ? 5000 : 8192;
                var key = (p.Item1, p.Item2, p.Item3, Mathf.RoundToInt(v.Uv.x * uk), Mathf.RoundToInt(v.Uv.y * uk), v.Src < 0 ? 0 : flip[t] + 1, v.Src * 100 + g.Zone[t]);
                if (at.TryGetValue(key, out int o)) up[Root(o)] = Root(t); else at[key] = t;
            }
        var list = new Dictionary<int, Isle>();
        for (int t = 0; t < n; t++)
        {
            int r = Root(t); if (!list.TryGetValue(r, out Isle s)) { s = new Isle { Id = list.Count, Zone = g.Zone[t], Own = g.V[g.T[t * 3]].Src < 0, Min = Vector2.one * 1e6f, Max = Vector2.one * -1e6f }; s.K = s.Own ? Density(s.Zone, true) : 1024 * Density(s.Zone, false); list[r] = s; }
            s.T.Add(t); s.Tris++; for (int k = 0; k < 3; k++) { Vector2 u = g.V[g.T[t * 3 + k]].Uv; s.Min = Vector2.Min(s.Min, u); s.Max = Vector2.Max(s.Max, u); }
        }
        foreach (Isle s in list.Values) { Vector2 d = (s.Max - s.Min) * s.K; s.Area = d.x * d.y; }
        return list.Values.ToList();
    }

    private const int Cell = 8, Cells = Size / Cell, Words = Cells / 64;

    private static bool Pack(Geo g, List<Isle> isles, float scale)
    {
        var used = new ulong[Cells][]; for (int i = 0; i < Cells; i++) used[i] = new ulong[Words + 1];
        foreach (Isle s in isles)
        {
            float k = s.K * scale; int w = Mathf.CeilToInt(((s.Max.x - s.Min.x) * k + 10) / Cell), h = Mathf.CeilToInt(((s.Max.y - s.Min.y) * k + 10) / Cell); if (w >= Cells || h >= Cells) return false;
            // which cells the island touches (with 5 px of free border)
            var bits = new bool[h, w];
            foreach (int t in s.T)
            {
                Vector2 a = (g.V[g.T[t * 3]].Uv - s.Min) * k + Vector2.one * 5, b = (g.V[g.T[t * 3 + 1]].Uv - s.Min) * k + Vector2.one * 5, c = (g.V[g.T[t * 3 + 2]].Uv - s.Min) * k + Vector2.one * 5; const float pad = 4.5f;
                float ar = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); if (ar < 0) (b, c) = (c, b);
                for (int y = Mathf.Max(0, (int)((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - pad) / Cell)); y < h && y * Cell <= Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + pad; y++)
                    for (int x = Mathf.Max(0, (int)((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - pad) / Cell)); x < w && x * Cell <= Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + pad; x++)
                    {
                        if (bits[y, x]) continue; float cx = (x + 0.5f) * Cell, cy = (y + 0.5f) * Cell, r = Cell * 0.5f + pad;
                        bool Out2(Vector2 p, Vector2 q) { Vector2 d = q - p; float n = Mathf.Abs(d.x) + Mathf.Abs(d.y); return d.x * (cy - p.y) - d.y * (cx - p.x) < -r * n; }
                        if (!Out2(a, b) && !Out2(b, c) && !Out2(c, a)) bits[y, x] = true;
                    }
            }
            var rows = new ulong[h][]; for (int y = 0; y < h; y++) { rows[y] = new ulong[Words + 1]; for (int x = 0; x < w; x++) if (bits[y, x]) rows[y][x >> 6] |= 1UL << (x & 63); }
            int words = (w >> 6) + 1; bool placed = false;
            for (int y = 0; y + h <= Cells && !placed; y++) for (int x = 0; x + w <= Cells; x++)
                {
                    int sh = x & 63, w0 = x >> 6; bool ok = true;
                    for (int r = 0; r < h && ok; r++) { ulong[] u = used[y + r], q = rows[r]; for (int i = 0; i < words; i++) { ulong v = q[i]; if (v == 0) continue; if ((u[Mathf.Min(Words, w0 + i)] & (v << sh)) != 0 || (sh > 0 && (u[Mathf.Min(Words, w0 + i + 1)] & (v >> (64 - sh))) != 0)) { ok = false; break; } } }
                    if (!ok) continue;
                    for (int r = 0; r < h; r++) { ulong[] u = used[y + r], q = rows[r]; for (int i = 0; i < words; i++) { ulong v = q[i]; if (v == 0) continue; u[Mathf.Min(Words, w0 + i)] |= v << sh; if (sh > 0) u[Mathf.Min(Words, w0 + i + 1)] |= v >> (64 - sh); } }
                    s.X = x * Cell + 5; s.Y = y * Cell + 5; placed = true; break;
                }
            if (!placed) return false;
        }
        return true;
    }

    /// <summary>Tangents that never become zero, also where a rim has no width in the picture.</summary>
    public static void Tangents(Geo g)
    {
        var t1 = new Vector3[g.V.Count]; var t2 = new Vector3[g.V.Count];
        for (int t = 0; t < g.Tris; t++)
        {
            int i = g.T[t * 3], j = g.T[t * 3 + 1], k = g.T[t * 3 + 2]; Vector3 e1 = g.V[j].P - g.V[i].P, e2 = g.V[k].P - g.V[i].P; Vector2 u1 = g.V[j].At - g.V[i].At, u2 = g.V[k].At - g.V[i].At; float d = u1.x * u2.y - u2.x * u1.y; if (Mathf.Abs(d) < 1e-14f) continue;
            Vector3 s = (e1 * u2.y - e2 * u1.y) / d, q = (e2 * u1.x - e1 * u2.x) / d; if (s.sqrMagnitude < 1e-12f) continue; float area = Vector3.Cross(e1, e2).magnitude; s = s.normalized * area; q = q.normalized * area;
            t1[i] += s; t1[j] += s; t1[k] += s; t2[i] += q; t2[j] += q; t2[k] += q;
        }
        for (int i = 0; i < g.V.Count; i++)
        {
            Geo.Vert v = g.V[i]; Vector3 t = Vector3.ProjectOnPlane(t1[i], v.N); if (t.sqrMagnitude < 1e-14f) t = Vector3.ProjectOnPlane(Mathf.Abs(v.N.x) < 0.8f ? Vector3.right : Vector3.up, v.N); t.Normalize();
            v.Tan = new Vector4(t.x, t.y, t.z, Vector3.Dot(Vector3.Cross(v.N, t), t2[i]) < 0 ? -1 : 1); g.V[i] = v;
        }
    }

    /// <summary>Fills the space between the islands with the nearest colours, so that small mips stay clean.</summary>
    public static void Spread(Color32[] c, bool[] on)
    {
        var lv = new List<(Vector4[] v, int s)>(); int S = Size; var v0 = new Vector4[S * S]; Parallel.For(0, v0.Length, i => v0[i] = on[i] ? new Vector4(c[i].r, c[i].g, c[i].b, 1) : Vector4.zero); var a0 = new float[S * S]; Parallel.For(0, a0.Length, i => a0[i] = on[i] ? c[i].a : 0);
        lv.Add((v0, S));
        while (lv[lv.Count - 1].s > 1)
        {
            var (p, s) = lv[lv.Count - 1]; int h = s / 2; var q = new Vector4[h * h];
            Parallel.For(0, h, y => { for (int x = 0; x < h; x++) { Vector4 k = p[y * 2 * s + x * 2] + p[y * 2 * s + x * 2 + 1] + p[(y * 2 + 1) * s + x * 2] + p[(y * 2 + 1) * s + x * 2 + 1]; q[y * h + x] = k.w > 0 ? k / k.w : Vector4.zero; } });
            lv.Add((q, h));
        }
        for (int l = lv.Count - 2; l >= 0; l--) { var (p, s) = lv[l]; var (q, h) = lv[l + 1]; Parallel.For(0, s, y => { for (int x = 0; x < s; x++) { int i = y * s + x; if (p[i].w <= 0) p[i] = q[(y / 2) * h + x / 2]; } }); }
        Vector4[] r = lv[0].v; Parallel.For(0, c.Length, i => { if (!on[i]) c[i] = new Color32((byte)r[i].x, (byte)r[i].y, (byte)r[i].z, 0); });
    }

    public static Texture2D ToTexture(Color32[] c, int size, bool alpha, bool linear)
    {
        var t = new Texture2D(size, size, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, true, linear); int k = Size / size;
        if (k == 1) t.SetPixels32(c);
        else
        {
            var d = new Color32[size * size]; Parallel.For(0, size, y => { for (int x = 0; x < size; x++) { int r = 0, g = 0, b = 0, a = 0; for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) { Color32 q = c[(y * k + j) * Size + x * k + i]; r += q.r; g += q.g; b += q.b; a += q.a; } int n = k * k; d[y * size + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n)); } });
            t.SetPixels32(d);
        }
        t.Apply(); return t;
    }
}
